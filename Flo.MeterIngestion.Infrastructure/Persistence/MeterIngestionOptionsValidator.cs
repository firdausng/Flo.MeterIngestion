using Microsoft.Extensions.Options;

namespace Flo.MeterIngestion.Infrastructure.Persistence;

public class MeterIngestionOptionsValidator : IValidateOptions<MeterIngestionOptions>
{
    public ValidateOptionsResult Validate(string? name, MeterIngestionOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.InputPath))
            errors.Add("MeterIngestion:InputPath is required.");

        if (options.BatchSize <= 0)
            errors.Add("MeterIngestion:BatchSize must be greater than 0.");

        return errors.Count > 0
            ? ValidateOptionsResult.Fail(errors)
            : ValidateOptionsResult.Success;
    }
}
