namespace Flo.MeterIngestion.Infrastructure.Persistence;

internal static class MeterReadingSql
{
    public const string Table = "meter_readings";
    public const string InsertPrefix = "INSERT INTO meter_readings (nmi, timestamp, consumption) VALUES";
    public const string ConflictClause = "ON CONFLICT (nmi, timestamp) DO NOTHING";
}
