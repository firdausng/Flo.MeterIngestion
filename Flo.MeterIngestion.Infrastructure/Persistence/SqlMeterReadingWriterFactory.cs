using System.Text;
using Flo.MeterIngestion.Application.Contracts;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Flo.MeterIngestion.Infrastructure.Persistence;

public sealed class SqlMeterReadingWriterFactory(
    IOptions<MeterIngestionOptions> options,
    ILogger<SqlMeterReadingWriter> logger)
{
    public IMeterReadingWriter Create()
    {
        var outputPath = options.Value.OutputPath;

        if (string.IsNullOrWhiteSpace(outputPath))
            return new SqlMeterReadingWriter(Console.Out, "", options, logger);

        var resolvedPath = AppendTimestamp(outputPath);
        EnsureDirectoryExists(resolvedPath);

        var writer = new StreamWriter(resolvedPath, append: false, encoding: Encoding.UTF8);
        return new SqlMeterReadingWriter(writer, resolvedPath, options, logger);
    }

    private static string AppendTimestamp(string path)
    {
        var directory = Path.GetDirectoryName(path) ?? "";
        var fileName = Path.GetFileNameWithoutExtension(path);
        var extension = Path.GetExtension(path);
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

        return Path.Combine(directory, $"{fileName}_{timestamp}{extension}");
    }

    private static void EnsureDirectoryExists(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
    }
}
