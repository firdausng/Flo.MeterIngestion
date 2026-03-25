namespace Flo.MeterIngestion.Application.Models;

public sealed record MeterReading(string Nmi, DateTime Timestamp, decimal Consumption);
