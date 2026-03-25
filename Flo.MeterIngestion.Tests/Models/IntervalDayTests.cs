using Flo.MeterIngestion.Application.Models;
using FluentAssertions;

namespace Flo.MeterIngestion.Tests.Models;

public class IntervalDayTests
{
    [Fact]
    public void ToReadings_30MinInterval_Returns48Readings()
    {
        var values = Enumerable.Range(0, 48).Select(i => (decimal)i).ToList();
        var day = new IntervalDay(new DateOnly(2005, 3, 1), values);

        var readings = day.ToReadings("NMI0000001", 30).ToList();

        readings.Should().HaveCount(48);
    }

    [Fact]
    public void ToReadings_FirstTimestampIsMidnight()
    {
        var values = Enumerable.Range(0, 48).Select(_ => 0m).ToList();
        var day = new IntervalDay(new DateOnly(2005, 3, 1), values);

        var readings = day.ToReadings("NMI0000001", 30).ToList();

        readings.First().Timestamp.Should().Be(new DateTime(2005, 3, 1, 0, 0, 0));
    }

    [Fact]
    public void ToReadings_LastTimestampIs2330()
    {
        var values = Enumerable.Range(0, 48).Select(_ => 0m).ToList();
        var day = new IntervalDay(new DateOnly(2005, 3, 1), values);

        var readings = day.ToReadings("NMI0000001", 30).ToList();

        readings.Last().Timestamp.Should().Be(new DateTime(2005, 3, 1, 23, 30, 0));
    }

    [Fact]
    public void ToReadings_15MinInterval_Returns96Readings()
    {
        var values = Enumerable.Range(0, 96).Select(i => (decimal)i).ToList();
        var day = new IntervalDay(new DateOnly(2005, 3, 1), values);

        var readings = day.ToReadings("NMI0000001", 15).ToList();

        readings.Should().HaveCount(96);
    }

    [Fact]
    public void ToReadings_PreservesNmi()
    {
        var day = new IntervalDay(new DateOnly(2005, 3, 1), [1.5m]);

        var readings = day.ToReadings("NEM1201009", 30).ToList();

        readings.First().Nmi.Should().Be("NEM1201009");
    }

    [Fact]
    public void ToReadings_PreservesConsumptionValues()
    {
        var day = new IntervalDay(new DateOnly(2005, 3, 1), [0.461m, 0.810m]);

        var readings = day.ToReadings("NMI0000001", 30).ToList();

        readings[0].Consumption.Should().Be(0.461m);
        readings[1].Consumption.Should().Be(0.810m);
    }

    [Fact]
    public void ToReadings_TimestampsIncrementByIntervalLength()
    {
        var values = Enumerable.Range(0, 3).Select(_ => 0m).ToList();
        var day = new IntervalDay(new DateOnly(2005, 3, 1), values);

        var readings = day.ToReadings("NMI0000001", 30).ToList();

        readings[0].Timestamp.Should().Be(new DateTime(2005, 3, 1, 0, 0, 0));
        readings[1].Timestamp.Should().Be(new DateTime(2005, 3, 1, 0, 30, 0));
        readings[2].Timestamp.Should().Be(new DateTime(2005, 3, 1, 1, 0, 0));
    }
}
