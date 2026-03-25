using Flo.MeterIngestion.Application.Contracts;

namespace Flo.MeterIngestion.Infrastructure.FileSystem;

public sealed class InputResolver : IInputResolver
{
    public string[] Resolve(string inputPath)
    {
        if (string.IsNullOrWhiteSpace(inputPath))
            return [];

        if (Directory.Exists(inputPath))
            return Directory.GetFiles(inputPath, "*.nem12");

        if (File.Exists(inputPath))
            return [inputPath];

        return [];
    }
}
