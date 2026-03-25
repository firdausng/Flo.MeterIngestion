namespace Flo.MeterIngestion;

public sealed class MeterIngestionWorker(ILogger<MeterIngestionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
            logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
        }
    }
}