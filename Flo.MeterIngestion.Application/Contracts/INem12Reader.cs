using Flo.MeterIngestion.Application.Models;

namespace Flo.MeterIngestion.Application.Contracts;

public interface INem12Reader
{
    IAsyncEnumerable<(MeterDataBlock Block, IntervalDay Day)> ReadAsync(
        Stream stream,
        CancellationToken cancellationToken = default);
}
