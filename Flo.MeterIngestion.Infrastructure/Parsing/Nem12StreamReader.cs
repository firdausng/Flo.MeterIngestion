using System.Globalization;
using System.Runtime.CompilerServices;
using Flo.MeterIngestion.Application.Contracts;
using Flo.MeterIngestion.Application.Models;
using Microsoft.Extensions.Logging;

namespace Flo.MeterIngestion.Infrastructure.Parsing;

public sealed class Nem12StreamReader(ILogger<Nem12StreamReader> logger) : INem12Reader
{
    public async IAsyncEnumerable<(MeterDataBlock Block, IntervalDay Day)> ReadAsync(
        Stream stream,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(stream, leaveOpen: true);

        MeterDataBlock? currentBlock = null;
        var lineNumber = 0;

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            lineNumber++;

            if (string.IsNullOrWhiteSpace(line))
                continue;

            var fields = line.Split(',');

            switch (fields[0])
            {
                case "100":
                    ValidateHeader(fields, lineNumber);
                    break;

                case "200":
                    currentBlock = ParseMeterDataBlock(fields, lineNumber);
                    logger.LogDebug("Parsed meter block for NMI {Nmi} with {Interval}min intervals at line {Line}",
                        currentBlock.Nmi, currentBlock.IntervalLengthMinutes, lineNumber);
                    break;

                case "300":
                    if (currentBlock is null)
                        throw new InvalidDataException(
                            $"Line {lineNumber}: Interval data (300) encountered before any meter block (200).");

                    var day = ParseIntervalDay(fields, currentBlock.IntervalLengthMinutes, lineNumber);
                    yield return (currentBlock, day);
                    break;

                case "500":
                    logger.LogDebug("Skipping event record (500) at line {Line}", lineNumber);
                    break;

                case "900":
                    logger.LogDebug("End of file record (900) at line {Line}", lineNumber);
                    yield break;

                default:
                    logger.LogWarning("Unknown record type '{RecordType}' at line {Line}, skipping",
                        fields[0], lineNumber);
                    break;
            }
        }
    }

    private static void ValidateHeader(string[] fields, int lineNumber)
    {
        if (fields.Length < 2 || fields[1] != "NEM12")
            throw new InvalidDataException(
                $"Line {lineNumber}: File is not NEM12 format. Expected 'NEM12' in header, got '{(fields.Length >= 2 ? fields[1] : "")}'.");
    }

    private static MeterDataBlock ParseMeterDataBlock(string[] fields, int lineNumber)
    {
        if (fields.Length < 9)
            throw new InvalidDataException(
                $"Line {lineNumber}: Meter block (200) has insufficient fields. Expected at least 9, got {fields.Length}.");

        var nmi = fields[1];
        if (string.IsNullOrWhiteSpace(nmi) || nmi.Length > 10)
            throw new InvalidDataException(
                $"Line {lineNumber}: Invalid NMI '{nmi}'. Must be 1-10 characters.");

        if (!int.TryParse(fields[8], out var intervalLength) || intervalLength <= 0 || 1440 % intervalLength != 0)
            throw new InvalidDataException(
                $"Line {lineNumber}: Invalid interval length '{fields[8]}'. Must be a positive divisor of 1440.");

        return new MeterDataBlock(nmi, intervalLength);
    }

    private static IntervalDay ParseIntervalDay(string[] fields, int intervalLengthMinutes, int lineNumber)
    {
        if (fields.Length < 2)
            throw new InvalidDataException(
                $"Line {lineNumber}: Interval data (300) has insufficient fields.");

        if (!DateOnly.TryParseExact(fields[1], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw new InvalidDataException(
                $"Line {lineNumber}: Invalid date '{fields[1]}'. Expected format YYYYMMDD.");

        var expectedCount = 1440 / intervalLengthMinutes;
        var values = new decimal[expectedCount];

        for (var i = 0; i < expectedCount; i++)
        {
            var fieldIndex = i + 2;
            if (fieldIndex >= fields.Length)
                throw new InvalidDataException(
                    $"Line {lineNumber}: Expected {expectedCount} consumption values, but only found {i}.");

            if (!decimal.TryParse(fields[fieldIndex], CultureInfo.InvariantCulture, out var value))
                throw new InvalidDataException(
                    $"Line {lineNumber}: Cannot parse consumption value '{fields[fieldIndex]}' at index {i}.");

            values[i] = value;
        }

        return new IntervalDay(date, values);
    }
}
