# Flo.MeterIngestion

NEM12 meter data parser - reads energy consumption data and generate SQL INSERT statements for `meter_readings` table.

## How to Run

```bash
dotnet run --project Flo.MeterIngestion.Worker
```

Output will be written to `Output/meter_readings_<timestamp>.sql`. Can configure in `appsettings.json`:

```json
{
  "MeterIngestion": {
    "InputPath": "Data/sample.nem12",
    "OutputPath": "Output/meter_readings.sql",
    "BatchSize": 1000
  }
}
```

## How to Test

```bash
dotnet test
```

## Q1. What is the rationale for the technologies you have decided to use?

I go with C# .NET 10 because its what im most comfortable with and the async streaming support (`IAsyncEnumerable`) works really well for processing large data line by line without loading everything to memory.

For the project structure i use ASP.NET 10 Api project simply because it give me DI, configuration binding, and logging for free. I dont need to setup all that manually. And I know how it work since i work on this technology for quite some time.

I also include Dapper as alternative adapter for direct DB insertion. Its not the default because I realized the assessment mention no infrastructure after i Have implemented it, I decided not to remove it  to show how it can  look in real production env. Dapper is lightweight and i have full control on the SQL compare to heavy ORM like EF Core.

OpenTelemetry is added for observability - traces and metrics export to OTLP collector. Metrics are actively tracked during processing (rows processed, sources processed, batches flushed). Health check endpoint available at `/healthz`. This may seems not needed for simple cli ap but I am designed this app so that it can simply be extended to be a background service container that just run on K8s.

Serilog is used for structured logging with console and file sink. Console for when running, file sink (`Logs/meter-ingestion-<date>.log`) so we have log history after process finish. In production console log alone is not enough - you need to go back and check what happen.

For testing i use xUnit and FluentAssertions - pretty standard in .NET ecosystem. No special reason, just what i normally use.

I didnt use any CSV parser library because NEM12 format is quite straightforward, just split by comma and read by position. If the format have more complex case like quoted field or escape character then i would consider using one.

I follow the command/handler pattern but just wire it through DI directly.

## Q2. What would you have done differently if you had more time?

First thing i would do is wire up the Dapper adapter as the default path and do integration test with real database using Testcontainers. Right now the test only verify the SQL string output is correct but doesnt actually validate against real DB engine.

Magic string and magic number - right now, the app have quite a few magic string such as in Nem12StreamReader class. This can be better represented but due to my lack of knowledge of the domain, i defer this once i get the clarification by the business.

Better error handling - right now it fail on first bad row, i do not have much context if that acceptable or this need to be improved. I would imagine that I can also collect all the error with line number and report at the end. But this is a business decision that need to consulted

I also thinking to add more resilience to the app by introducing Polly for retry on transient DB failure and circuit breaker if DB is down. Also some kind of checkpointing so if it fail halfway through a big source it can resume from where it stop.

I also consider using `Channel<T>` to decouple the parser from the writer as producer-consumer pipeline. This would let parser read ahead while writer is flushing batch. But for current scope the `IAsyncEnumerable` loop is already fast enough - both parser and writer are fast. Channel would add more value when writer target slow sink like remote database.

Parallel processing - currently multiple sources in a folder process sequentially. Each source is independent so they could run in parallel with `Parallel.ForEachAsync`. Didnt add this because it add thread safety complexity for marginal benefit. If that is end up needed, then that can be planned

## Q3. What is the rationale for the design choices that you have made?

### Clean Architecture with Contracts (Ports & Adapters)

I am big believer of maintainable code that can be work on by multiple people in a team. Even for small project, i want it to be cleanly organized and easy to reason about, which is why i tend to implement basic Ports & Adapters patterns for small app.
To make this clean but simple, I split into 3 projects - Application, Infrastructure, and Worker. Application hold the contracts (interfaces) to external system and models (probably domain if this have more behavior), Infrastructure hold the implementation for both driven and driver adapter, Worker is the composition root that wire everything together but it can also be driving adapter if the business decide to have endpoint that can be used to upload files.

The other benefit is i can test parsing logic and SQL generation independently. And if i need to swap the input source or output target, i just change the DI registration without touching core logic. Application layer have zero dependency on file system, database, or any external system - all access go through contracts (`IStreamProvider`, `IInputResolver`, `INem12Reader`, `IMeterReadingWriter`).

For example if i need to read from S3 or blob storage instead of local file system, i just implement `IStreamProvider` and `IInputResolver` for that source and swap in DI. The handler and all core logic stay unchanged.

### Source-Agnostic Design

The Application layer use source-agnostic naming throughout. `ProcessMeterDataCommand` take a `Source` (not `FilePath`), `IStreamProvider` open a stream from any source, `IInputResolver` resolve sources to process. This mean the same core logic work whether input come from local file system, blob storage, S3, or any other source.

### Streaming with `IAsyncEnumerable`

The parser use `IAsyncEnumerable` to yield result lazily. Data is read line by line with `StreamReader`. At no point the whole content is loaded to memory. This is important because the requirement mention handle very large data. Memory usage stay constant regardless of source size.

### Timestamp computation in Domain

The domain model store interval day as array of consumption value - which is how NEM12 naturally represent the data. `IntervalDay.ToReadings()` convert index 0..47 into actual timestamp (e.g `2005-03-01 00:00`, `2005-03-01 00:30`, etc) because the interval length and what time each reading represent is domain knowledge. The writer just receive resolved `MeterReading(nmi, timestamp, consumption)` and persist it - it dont need to know about interval lengths or how to compute timestamps.

### SQL output as default

The assessment say "does not include any form of infrastructure and deployment code". If i default to Dapper adapter it need running database which is infrastructure dependency. So i default to SQL output - assessor can just `dotnet run` and check the output. The Dapper adapter is there to show the production path but its not the default.

### Idempotent INSERT with ON CONFLICT DO NOTHING

The `meter_readings` table have UNIQUE constraint on `(nmi, timestamp)`. Running the same source twice should not fail or create duplicate. I use `ON CONFLICT (nmi, timestamp) DO NOTHING` - duplicate row is silently skipped. This is stored as shared constant in `MeterReadingSql` class and used by both `SqlMeterReadingWriter` and `DapperMeterReadingWriter`.

I choose DO NOTHING over DO UPDATE because for idempotency the definition is "running same operation multiple time produce same result". DO UPDATE solve different problem (data correction) which is a business decision that should be clarify with the business first.

### Batched INSERT

Instead of one INSERT per row i batch them (default 1000 row per INSERT statement). Less I/O for output and less round trip if using database. Batch size is configurable through `appsettings.json`.

### Timestamped output

Each run generate output like `meter_readings_20250325_143022.sql` instead of overwriting same output. Give you a trail of what was generated and when. Previous run output is preserved.

### Single source and folder input

`InputPath` config accept either a source path or folder path. If folder, it enumerate all `*.nem12` sources and process them sequentially. Each source get its own scoped DI (own writer, own output). One bad source log error and continue to next - doesnt stop the whole batch. Input resolution is behind `IInputResolver` contract - Application is self contained and do not need to know external concern.

### Configuration validation

`MeterIngestionOptionsValidator` implement `IValidateOptions<T>` to validate configuration at startup. If `InputPath` is empty or `BatchSize` is not positive, app fail immediately with clear error message instead of failing later at runtime with confusing error.

### Metrics

Three counters tracked via `System.Diagnostics.Metrics` and exported through OpenTelemetry:
- `meter_ingestion.rows_processed` - total consumption rows processed
- `meter_ingestion.sources_processed` - total sources completed
- `meter_ingestion.batches_flushed` - total SQL batches written

### Fail fast on bad data

Parser throw `InvalidDataException` with line number for any malformed input. For batch ingestion tool its better to tell exactly what went wrong rather than silently skip bad row and produce wrong output. Can always change this later if business dont like this and want partial ingestion.

### Serilog with console and file sink

Structured logging through Serilog. Console sink for runtime output, file sink with daily rolling for log history. OpenTelemetry handle traces and metrics separately. All existing `ILogger<T>` call in Application and Infrastructure layer work unchanged because Serilog plug into `Microsoft.Extensions.Logging`.
