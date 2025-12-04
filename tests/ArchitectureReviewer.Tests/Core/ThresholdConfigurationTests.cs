using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.Validators;
using FluentAssertions;
using Xunit;

public class ThresholdConfigurationTests
{
    [Fact]
    public void DefaultThresholds_ShouldBeReasonable()
    {
        // Arrange
        var config = new ThresholdConfiguration();

        // Assert
        config.MaxCyclomaticComplexity.Should().BeGreaterThan(0);
        config.MaxMethodLength.Should().BeGreaterThan(0);
        config.MaxClassLength.Should().BeGreaterThan(0);
        config.MaxParameterCount.Should().BeGreaterThan(0);
        config.MaxCouplingDensity.Should().BeInRange(0.0, 1.0);
        config.MinCohesion.Should().BeInRange(0.0, 1.0);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(20)]
    [InlineData(10)]
    public void MaxCyclomaticComplexity_ShouldAcceptValidValues(int value)
    {
        // Arrange
        var config = new ThresholdConfiguration { MaxCyclomaticComplexity = value };
        var validator = new ThresholdConfigurationValidator();

        // Act
        var result = validator.Validate(config);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public void MaxCyclomaticComplexity_ShouldRejectInvalidValues(int value)
    {
        // Arrange
        var config = new ThresholdConfiguration { MaxCyclomaticComplexity = value };
        var validator = new ThresholdConfigurationValidator();

        // Act
        var result = validator.Validate(config);

        // Assert
        result.IsValid.Should().BeFalse();
    }
}
