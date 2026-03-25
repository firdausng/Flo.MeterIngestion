using Flo.MeterIngestion.Monitoring;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Flo.MeterIngestion.Extensions;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddConsumer(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHostedService<MeterIngestionWorker>();
        return services;
    }
    
    public static IServiceCollection AddAppOpenTelemetry(this IServiceCollection services, IConfiguration configuration, ILoggingBuilder builderLogging)
    {
        builderLogging.AddOpenTelemetry(opt =>
        {
            opt.AddOtlpExporter();
        });
        services.AddOpenTelemetry()
            .ConfigureResource(builder =>
            {
                builder.AddService(DiagnosticsConfig.ServiceName)
                    .AddAttributes(new List<KeyValuePair<string, object>>
                    {
                        new("app-region", "localhost")
                    });
            })
            .WithTracing(providerBuilder =>
                {
                    providerBuilder
                        .AddSource(DiagnosticsConfig.ServiceName)
                        .ConfigureResource(resource => resource.AddService(DiagnosticsConfig.ServiceName))
                        .AddAspNetCoreInstrumentation()
                        .AddHttpClientInstrumentation()
                        .AddOtlpExporter(opts => { opts.Endpoint = new Uri("http://localhost:4317"); });
                }
            )
            .WithMetrics(providerBuilder =>
            {
                providerBuilder
                    .AddAspNetCoreInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddMeter(DiagnosticsConfig.Meter.Name)
                    .AddHttpClientInstrumentation()
                    .AddMeter("Microsoft.AspNetCore.Hosting","Microsoft.AspNetCore.Server.Kestrel", "System.Net.Http", "events.publisher")
                    .AddView("http.server.request.duration",
                        new ExplicitBucketHistogramConfiguration
                        {
                            Boundaries =
                            [
                                0, 0.005, 0.01, 0.025, 0.05,
                                0.075, 0.1, 0.25, 0.5, 0.75, 1, 2.5, 5, 7.5, 10
                            ]
                        })
                    // .AddPrometheusExporter(o => o.DisableTotalNameSuffixForCounters = true)
                    .AddOtlpExporter(opts => { opts.Endpoint = new Uri("http://localhost:4317"); });
            });
        
        return services;
    }
}