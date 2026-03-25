using System.Diagnostics.Metrics;

namespace Flo.MeterIngestion.Application.Monitoring;

public static class MeterIngestionMetrics
{
    public static readonly Meter Meter = new("MeterIngestion");

    public static readonly Counter<long> RowsProcessed =
        Meter.CreateCounter<long>("meter_ingestion.rows_processed", "rows", "Total rows processed");

    public static readonly Counter<long> SourcesProcessed =
        Meter.CreateCounter<long>("meter_ingestion.sources_processed", "sources", "Total sources processed");

    public static readonly Counter<long> BatchesFlushed =
        Meter.CreateCounter<long>("meter_ingestion.batches_flushed", "batches", "Total batches flushed");
}
