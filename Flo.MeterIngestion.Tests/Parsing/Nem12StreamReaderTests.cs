using System.Text;
using Flo.MeterIngestion.Application.Models;
using Flo.MeterIngestion.Infrastructure.Parsing;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace Flo.MeterIngestion.Tests.Parsing;

public class Nem12StreamReaderTests
{
    private readonly Nem12StreamReader _sut = new(NullLogger<Nem12StreamReader>.Instance);

    private static Stream ToStream(string content) =>
        new MemoryStream(Encoding.UTF8.GetBytes(content));

    [Fact]
    public async Task ReadAsync_ValidFile_YieldsExpectedBlockDayPairs()
    {
        await using var stream = File.OpenRead("TestData/sample.nem12");

        var results = new List<(MeterDataBlock Block, IntervalDay Day)>();
        await foreach (var item in _sut.ReadAsync(stream))
            results.Add(item);

        results.Should().HaveCount(3); // NEM1201009: 2 days, NEM1201010: 1 day
        results.Count(r => r.Block.Nmi == "NEM1201009").Should().Be(2);
        results.Count(r => r.Block.Nmi == "NEM1201010").Should().Be(1);
    }

    [Fact]
    public async Task ReadAsync_ParsesNmiCorrectly()
    {
        await using var stream = File.OpenRead("TestData/sample.nem12");

        var results = new List<(MeterDataBlock Block, IntervalDay Day)>();
        await foreach (var item in _sut.ReadAsync(stream))
            results.Add(item);

        results.First().Block.Nmi.Should().Be("NEM1201009");
        results.First().Block.IntervalLengthMinutes.Should().Be(30);
    }

    [Fact]
    public async Task ReadAsync_ParsesIntervalDayWith48Values()
    {
        await using var stream = File.OpenRead("TestData/sample.nem12");

        var results = new List<(MeterDataBlock Block, IntervalDay Day)>();
        await foreach (var item in _sut.ReadAsync(stream))
            results.Add(item);

        results.First().Day.ConsumptionValues.Should().HaveCount(48);
        results.First().Day.Date.Should().Be(new DateOnly(2005, 3, 1));
    }

    [Fact]
    public async Task ReadAsync_ParsesConsumptionValues()
    {
        await using var stream = File.OpenRead("TestData/sample.nem12");

        var results = new List<(MeterDataBlock Block, IntervalDay Day)>();
        await foreach (var item in _sut.ReadAsync(stream))
            results.Add(item);

        var firstDay = results.First().Day;
        firstDay.ConsumptionValues[0].Should().Be(0m);   // first value is 0
        firstDay.ConsumptionValues[12].Should().Be(0.461m); // first non-zero
        firstDay.ConsumptionValues[47].Should().Be(0.231m); // last value
    }

    [Fact]
    public async Task ReadAsync_NonNem12Header_ThrowsInvalidDataException()
    {
        var content = "100,CSV,200506081149,UNITEDDP,NEMMCO\n900\n";
        await using var stream = ToStream(content);

        var act = async () =>
        {
            await foreach (var _ in _sut.ReadAsync(stream)) { }
        };

        await act.Should().ThrowAsync<InvalidDataException>()
            .WithMessage("*not NEM12*");
    }

    [Fact]
    public async Task ReadAsync_300BeforeAny200_ThrowsInvalidDataException()
    {
        var content = "100,NEM12,200506081149,UNITEDDP,NEMMCO\n300,20050301,0,0\n900\n";
        await using var stream = ToStream(content);

        var act = async () =>
        {
            await foreach (var _ in _sut.ReadAsync(stream)) { }
        };

        await act.Should().ThrowAsync<InvalidDataException>()
            .WithMessage("*before any meter block*");
    }

    [Fact]
    public async Task ReadAsync_SkipsRecord500()
    {
        var content = """
            100,NEM12,200506081149,UNITEDDP,NEMMCO
            200,NMI0000001,E1E2,1,E1,N1,01009,kWh,30,20050610
            300,20050301,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,A,,,20050310121004,
            500,O,S01009,20050310121004,
            900
            """;
        await using var stream = ToStream(content);

        var results = new List<(MeterDataBlock, IntervalDay)>();
        await foreach (var item in _sut.ReadAsync(stream))
            results.Add(item);

        results.Should().HaveCount(1);
    }
}
