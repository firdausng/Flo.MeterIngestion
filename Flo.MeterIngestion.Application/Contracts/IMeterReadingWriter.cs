using Flo.MeterIngestion.Application.Models;

namespace Flo.MeterIngestion.Application.Contracts;

public interface IMeterReadingWriter : IAsyncDisposable
{
    Task WriteAsync(MeterReading reading, CancellationToken cancellationToken = default);

    Task FlushAsync(CancellationToken cancellationToken = default);
}
