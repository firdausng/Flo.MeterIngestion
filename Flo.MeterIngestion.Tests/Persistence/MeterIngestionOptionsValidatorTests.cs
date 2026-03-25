using Flo.MeterIngestion.Infrastructure.Persistence;
using FluentAssertions;

namespace Flo.MeterIngestion.Tests.Persistence;

public class MeterIngestionOptionsValidatorTests
{
    private readonly MeterIngestionOptionsValidator _sut = new();

    [Fact]
    public void Validate_ValidOptions_ReturnsSuccess()
    {
        var options = new MeterIngestionOptions { InputPath = "Data/sample.nem12", BatchSize = 1000 };

        var result = _sut.Validate(null, options);

        result.Succeeded.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public void Validate_EmptyInputPath_ReturnsFail(string? inputPath)
    {
        var options = new MeterIngestionOptions { InputPath = inputPath!, BatchSize = 1000 };

        var result = _sut.Validate(null, options);

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("InputPath");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Validate_InvalidBatchSize_ReturnsFail(int batchSize)
    {
        var options = new MeterIngestionOptions { InputPath = "Data/sample.nem12", BatchSize = batchSize };

        var result = _sut.Validate(null, options);

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("BatchSize");
    }

    [Fact]
    public void Validate_MultipleErrors_ReportsAll()
    {
        var options = new MeterIngestionOptions { InputPath = "", BatchSize = 0 };

        var result = _sut.Validate(null, options);

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("InputPath");
        result.FailureMessage.Should().Contain("BatchSize");
    }
}
