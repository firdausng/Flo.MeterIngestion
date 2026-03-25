using Flo.MeterIngestion.Application.Features.ProcessMeterData;
using Microsoft.Extensions.DependencyInjection;

namespace Flo.MeterIngestion.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddTransient<ProcessMeterDataHandler>();
        return services;
    }
}
