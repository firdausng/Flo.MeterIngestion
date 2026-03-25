using Flo.MeterIngestion.Application.Features.ProcessMeterData;
using Flo.MeterIngestion.Infrastructure.FileSystem;
using Flo.MeterIngestion.Infrastructure.Parsing;
using Flo.MeterIngestion.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Flo.MeterIngestion.Tests.Features;

public class ProcessMeterDataHandlerTests
{
    private static ProcessMeterDataHandler CreateHandler(StringWriter output, int batchSize = 1000)
    {
        var reader = new Nem12StreamReader(NullLogger<Nem12StreamReader>.Instance);
        var options = Options.Create(new MeterIngestionOptions { BatchSize = batchSize });
        var writer = new SqlMeterReadingWriter(output, "", options, NullLogger<SqlMeterReadingWriter>.Instance);
        var streamProvider = new FileStreamProvider();

        return new ProcessMeterDataHandler(
            reader,
            writer,
            streamProvider,
            NullLogger<ProcessMeterDataHandler>.Instance);
    }

    [Fact]
    public async Task HandleAsync_SampleSource_ProducesCorrectRowCount()
    {
        var output = new StringWriter();
        var handler = CreateHandler(output);

        await handler.HandleAsync(new ProcessMeterDataCommand("TestData/sample.nem12"));

        var sql = output.ToString();
        var nmi1Count = sql.Split("'NEM1201009'").Length - 1;
        var nmi2Count = sql.Split("'NEM1201010'").Length - 1;

        nmi1Count.Should().Be(96);  // 2 days x 48
        nmi2Count.Should().Be(48);  // 1 day x 48
        (nmi1Count + nmi2Count).Should().Be(144);
    }

    [Fact]
    public async Task HandleAsync_SampleSource_ContainsExpectedNmis()
    {
        var output = new StringWriter();
        var handler = CreateHandler(output);

        await handler.HandleAsync(new ProcessMeterDataCommand("TestData/sample.nem12"));

        var sql = output.ToString();
        sql.Should().Contain("'NEM1201009'");
        sql.Should().Contain("'NEM1201010'");
    }

    [Fact]
    public async Task HandleAsync_SampleSource_TimestampsStartAtMidnight()
    {
        var output = new StringWriter();
        var handler = CreateHandler(output);

        await handler.HandleAsync(new ProcessMeterDataCommand("TestData/sample.nem12"));

        var sql = output.ToString();
        sql.Should().Contain("'2005-03-01 00:00:00'");
        sql.Should().Contain("'2005-03-01 23:30:00'");
    }
}
