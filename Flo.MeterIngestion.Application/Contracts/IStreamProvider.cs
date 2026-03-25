namespace Flo.MeterIngestion.Application.Contracts;

public interface IStreamProvider
{
    Task<Stream> OpenAsync(string path, CancellationToken cancellationToken = default);
}
