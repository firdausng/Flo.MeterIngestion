namespace Flo.MeterIngestion.Infrastructure.Persistence;

public sealed class MeterIngestionOptions
{
    public const string SectionName = "MeterIngestion";

    public string InputPath { get; set; } = string.Empty;
    public string OutputPath { get; set; } = string.Empty;
    public string ConnectionString { get; set; } = string.Empty;
    public int BatchSize { get; set; } = 1000;
}
