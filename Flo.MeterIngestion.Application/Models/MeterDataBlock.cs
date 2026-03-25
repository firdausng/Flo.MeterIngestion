namespace Flo.MeterIngestion.Application.Models;

public sealed record MeterDataBlock(string Nmi, int IntervalLengthMinutes);
