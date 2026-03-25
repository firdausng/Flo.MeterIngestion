namespace Flo.MeterIngestion.Application.Models;

public sealed record IntervalDay(DateOnly Date, IReadOnlyList<decimal> ConsumptionValues)
{
    public IEnumerable<MeterReading> ToReadings(string nmi, int intervalLengthMinutes)
    {
        var baseTimestamp = Date.ToDateTime(TimeOnly.MinValue);

        for (var i = 0; i < ConsumptionValues.Count; i++)
        {
            yield return new MeterReading(
                nmi,
                baseTimestamp.AddMinutes(i * intervalLengthMinutes),
                ConsumptionValues[i]);
        }
    }
}
