using Flo.MeterIngestion.Application.Contracts;

namespace Flo.MeterIngestion.Infrastructure.FileSystem;

public sealed class FileStreamProvider : IStreamProvider
{
    public Task<Stream> OpenAsync(string path, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<Stream>(File.OpenRead(path));
    }
}
