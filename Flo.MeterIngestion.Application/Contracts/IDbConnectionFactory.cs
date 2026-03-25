using System.Data;

namespace Flo.MeterIngestion.Application.Contracts;

public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}
