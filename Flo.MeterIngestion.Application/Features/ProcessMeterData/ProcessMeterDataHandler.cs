using Flo.MeterIngestion.Application.Contracts;
using Flo.MeterIngestion.Application.Monitoring;
using Microsoft.Extensions.Logging;

namespace Flo.MeterIngestion.Application.Features.ProcessMeterData;

public sealed class ProcessMeterDataHandler(
    INem12Reader reader,
    IMeterReadingWriter writer,
    IStreamProvider streamProvider,
    ILogger<ProcessMeterDataHandler> logger)
{
    public async Task HandleAsync(ProcessMeterDataCommand command, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Processing NEM12 source: {Source}", command.Source);

        await using var stream = await streamProvider.OpenAsync(command.Source, cancellationToken);

        await foreach (var (block, day) in reader.ReadAsync(stream, cancellationToken))
        {
            foreach (var reading in day.ToReadings(block.Nmi, block.IntervalLengthMinutes))
            {
                await writer.WriteAsync(reading, cancellationToken);
            }

            MeterIngestionMetrics.RowsProcessed.Add(day.ConsumptionValues.Count);
        }

        await writer.FlushAsync(cancellationToken);

        MeterIngestionMetrics.SourcesProcessed.Add(1);
        logger.LogInformation("Finished processing NEM12 source: {Source}", command.Source);
    }
}
