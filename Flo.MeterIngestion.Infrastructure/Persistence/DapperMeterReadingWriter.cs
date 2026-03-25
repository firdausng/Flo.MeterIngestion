using Dapper;
using Flo.MeterIngestion.Application.Contracts;
using Flo.MeterIngestion.Application.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Flo.MeterIngestion.Infrastructure.Persistence;

public sealed class DapperMeterReadingWriter : IMeterReadingWriter
{
    private static readonly string InsertSql =
        $"{MeterReadingSql.InsertPrefix} (@Nmi, @Timestamp, @Consumption) {MeterReadingSql.ConflictClause}";

    private readonly IDbConnectionFactory _connectionFactory;
    private readonly int _batchSize;
    private readonly ILogger<DapperMeterReadingWriter> _logger;
    private readonly List<MeterReading> _batch = [];
    private int _totalRows;

    public DapperMeterReadingWriter(
        IDbConnectionFactory connectionFactory,
        IOptions<MeterIngestionOptions> options,
        ILogger<DapperMeterReadingWriter> logger)
    {
        _connectionFactory = connectionFactory;
        _batchSize = options.Value.BatchSize;
        _logger = logger;
    }

    public async Task WriteAsync(MeterReading reading, CancellationToken cancellationToken = default)
    {
        _batch.Add(reading);

        if (_batch.Count >= _batchSize)
            await FlushBatchAsync(cancellationToken);
    }

    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        await FlushBatchAsync(cancellationToken);
        _logger.LogInformation("Ingestion complete. Total rows inserted: {TotalRows}", _totalRows);
    }

    public async ValueTask DisposeAsync()
    {
        if (_batch.Count > 0)
            await FlushBatchAsync();
    }

    private async Task FlushBatchAsync(CancellationToken cancellationToken = default)
    {
        if (_batch.Count == 0)
            return;

        using var connection = _connectionFactory.CreateConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();
        await connection.ExecuteAsync(InsertSql, _batch, transaction);
        transaction.Commit();

        _totalRows += _batch.Count;
        _logger.LogDebug("Flushed batch of {RowCount} rows (total: {TotalRows})", _batch.Count, _totalRows);

        _batch.Clear();
    }
}
