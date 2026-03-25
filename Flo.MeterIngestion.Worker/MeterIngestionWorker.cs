using Flo.MeterIngestion.Application.Contracts;
using Flo.MeterIngestion.Application.Features.ProcessMeterData;
using Flo.MeterIngestion.Infrastructure.Persistence;
using Microsoft.Extensions.Options;

namespace Flo.MeterIngestion.Worker;

public sealed class MeterIngestionWorker(
    IServiceScopeFactory scopeFactory,
    IInputResolver inputResolver,
    IOptions<MeterIngestionOptions> options,
    IHostApplicationLifetime lifetime,
    ILogger<MeterIngestionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var inputPath = options.Value.InputPath;
            var sources = inputResolver.Resolve(inputPath);

            if (sources.Length == 0)
            {
                logger.LogError("No NEM12 sources found at: {InputPath}", inputPath);
                return;
            }

            logger.LogInformation("Processing {SourceCount} NEM12 source(s) from {InputPath}", sources.Length, inputPath);

            foreach (var source in sources)
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var handler = scope.ServiceProvider.GetRequiredService<ProcessMeterDataHandler>();
                    await handler.HandleAsync(new ProcessMeterDataCommand(source), stoppingToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to process source: {Source}", source);
                }
            }
        }
        finally
        {
            lifetime.StopApplication();
        }
    }
}
