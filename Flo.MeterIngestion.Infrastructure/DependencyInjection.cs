using Flo.MeterIngestion.Application.Contracts;
using Flo.MeterIngestion.Infrastructure.FileSystem;
using Flo.MeterIngestion.Infrastructure.Parsing;
using Flo.MeterIngestion.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Flo.MeterIngestion.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MeterIngestionOptions>(configuration.GetSection(MeterIngestionOptions.SectionName));
        services.AddSingleton<IValidateOptions<MeterIngestionOptions>, MeterIngestionOptionsValidator>();

        services.AddSingleton<IInputResolver, InputResolver>();
        services.AddSingleton<IStreamProvider, FileStreamProvider>();
        services.AddTransient<INem12Reader, Nem12StreamReader>();
        services.AddTransient<SqlMeterReadingWriterFactory>();
        services.AddTransient<IMeterReadingWriter>(sp => sp.GetRequiredService<SqlMeterReadingWriterFactory>().Create());

        return services;
    }
}
