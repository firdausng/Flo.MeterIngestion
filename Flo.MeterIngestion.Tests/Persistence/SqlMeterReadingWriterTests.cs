using Flo.MeterIngestion.Application.Models;
using Flo.MeterIngestion.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Flo.MeterIngestion.Tests.Persistence;

public class SqlMeterReadingWriterTests
{
    private static SqlMeterReadingWriter CreateWriter(StringWriter output, int batchSize = 1000)
    {
        var options = Options.Create(new MeterIngestionOptions { BatchSize = batchSize });
        return new SqlMeterReadingWriter(output, "", options, NullLogger<SqlMeterReadingWriter>.Instance);
    }

    private static List<MeterReading> CreateReadings(string nmi, DateOnly date, int intervalMinutes, int count)
    {
        var baseTimestamp = date.ToDateTime(TimeOnly.MinValue);
        return Enumerable.Range(0, count)
            .Select(i => new MeterReading(nmi, baseTimestamp.AddMinutes(i * intervalMinutes), i * 0.1m))
            .ToList();
    }

    [Fact]
    public async Task WriteAsync_48Readings_Generates48ValueTuples()
    {
        var output = new StringWriter();
        var writer = CreateWriter(output);
        var readings = CreateReadings("NMI0000001", new DateOnly(2005, 3, 1), 30, 48);

        foreach (var reading in readings)
            await writer.WriteAsync(reading);
        await writer.FlushAsync();

        var sql = output.ToString();
        sql.Should().Contain("INSERT INTO meter_readings");
        var valueCount = sql.Split("('NMI0000001'").Length - 1;
        valueCount.Should().Be(48);
    }

    [Fact]
    public async Task WriteAsync_CorrectTimestampInOutput()
    {
        var output = new StringWriter();
        var writer = CreateWriter(output);
        var readings = CreateReadings("NMI0000001", new DateOnly(2005, 3, 1), 30, 48);

        foreach (var reading in readings)
            await writer.WriteAsync(reading);
        await writer.FlushAsync();

        var sql = output.ToString();
        sql.Should().Contain("'2005-03-01 00:00:00'");
        sql.Should().Contain("'2005-03-01 00:30:00'");
        sql.Should().Contain("'2005-03-01 23:30:00'");
    }

    [Fact]
    public async Task WriteAsync_96Readings_Generates96ValueTuples()
    {
        var output = new StringWriter();
        var writer = CreateWriter(output);
        var readings = CreateReadings("NMI0000001", new DateOnly(2005, 3, 1), 15, 96);

        foreach (var reading in readings)
            await writer.WriteAsync(reading);
        await writer.FlushAsync();

        var sql = output.ToString();
        var valueCount = sql.Split("('NMI0000001'").Length - 1;
        valueCount.Should().Be(96);
    }

    [Fact]
    public async Task WriteAsync_BatchesSqlCorrectly()
    {
        var output = new StringWriter();
        var writer = CreateWriter(output, batchSize: 10);
        var readings = CreateReadings("NMI0000001", new DateOnly(2005, 3, 1), 30, 48);

        foreach (var reading in readings)
            await writer.WriteAsync(reading);
        await writer.FlushAsync();

        var sql = output.ToString();
        var insertCount = sql.Split("INSERT INTO meter_readings").Length - 1;
        insertCount.Should().Be(5); // 48 rows / 10 batch = 4 full + 1 partial
    }

    [Fact]
    public async Task WriteAsync_FormatsDecimalValues()
    {
        var output = new StringWriter();
        var writer = CreateWriter(output);

        await writer.WriteAsync(new MeterReading("NMI0000001", new DateTime(2005, 3, 1), 0.461m));
        await writer.FlushAsync();

        var sql = output.ToString();
        sql.Should().Contain("0.461");
    }

    [Fact]
    public async Task WriteAsync_GeneratesValidSqlSyntax()
    {
        var output = new StringWriter();
        var writer = CreateWriter(output);

        await writer.WriteAsync(new MeterReading("NMI0000001", new DateTime(2005, 3, 1), 0m));
        await writer.FlushAsync();

        var sql = output.ToString();
        sql.Should().StartWith("INSERT INTO meter_readings (nmi, timestamp, consumption) VALUES\n");
        sql.Should().Contain("ON CONFLICT (nmi, timestamp) DO NOTHING");
        sql.Trim().Should().EndWith(";");
    }
}
