using System.Data;
using Flo.MeterIngestion.Application.Contracts;
using Microsoft.Extensions.Options;

namespace Flo.MeterIngestion.Infrastructure.Persistence;

public sealed class DbConnectionFactory(
    Func<string, IDbConnection> connectionProvider,
    IOptions<MeterIngestionOptions> options) : IDbConnectionFactory
{
    public IDbConnection CreateConnection()
    {
        return connectionProvider(options.Value.ConnectionString);
    }
}
