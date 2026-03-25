using System.Globalization;
using System.Text;
using Flo.MeterIngestion.Application.Contracts;
using Flo.MeterIngestion.Application.Models;
using Flo.MeterIngestion.Application.Monitoring;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Flo.MeterIngestion.Infrastructure.Persistence;

public sealed class SqlMeterReadingWriter : IMeterReadingWriter
{
    private readonly TextWriter _output;
    private readonly int _batchSize;
    private readonly string _outputPath;
    private readonly ILogger<SqlMeterReadingWriter> _logger;
    private readonly StringBuilder _batch = new();
    private int _rowCount;
    private int _totalRows;

    public SqlMeterReadingWriter(
        TextWriter output,
        string outputPath,
        IOptions<MeterIngestionOptions> options,
        ILogger<SqlMeterReadingWriter> logger)
    {
        _output = output;
        _batchSize = options.Value.BatchSize;
        _outputPath = outputPath;
        _logger = logger;
    }

    public async Task WriteAsync(MeterReading reading, CancellationToken cancellationToken = default)
    {
        if (_rowCount == 0)
            _batch.Append($"{MeterReadingSql.InsertPrefix}\n");
        else
            _batch.Append(",\n");

        _batch.Append(CultureInfo.InvariantCulture,
            $"  ('{reading.Nmi}', '{reading.Timestamp:yyyy-MM-dd HH:mm:ss}', {reading.Consumption})");

        _rowCount++;

        if (_rowCount >= _batchSize)
            await FlushBatchAsync(cancellationToken);
    }

    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        await FlushBatchAsync(cancellationToken);
        var destination = string.IsNullOrWhiteSpace(_outputPath) ? "stdout" : _outputPath;
        _logger.LogInformation("SQL generation complete. Total rows: {TotalRows}, output: {Destination}", _totalRows, destination);
    }

    public async ValueTask DisposeAsync()
    {
        if (_rowCount > 0)
            await FlushBatchAsync();

        if (_output != Console.Out && _output != Console.Error)
            await _output.DisposeAsync();
    }

    private async Task FlushBatchAsync(CancellationToken cancellationToken = default)
    {
        if (_rowCount == 0)
            return;

        _batch.Append($"\n{MeterReadingSql.ConflictClause};\n");

        await _output.WriteAsync(_batch, cancellationToken);
        await _output.FlushAsync(cancellationToken);

        _totalRows += _rowCount;
        MeterIngestionMetrics.BatchesFlushed.Add(1);
        _logger.LogDebug("Flushed batch of {RowCount} rows (total: {TotalRows})", _rowCount, _totalRows);

        _batch.Clear();
        _rowCount = 0;
    }
}
