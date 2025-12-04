using ArchitectureReviewer.Core;
using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.Validators;
using Microsoft.Extensions.Logging.Abstractions;
using FluentAssertions;
using Xunit;

public class LLMConfigurationTests
{
    [Fact]
    public void DefaultConfiguration_ShouldBeMockMode()
    {
        // Arrange
        var loader = new ConfigurationLoader(
            NullLogger<ConfigurationLoader>.Instance,
            new ReviewerConfigurationValidator());
        var config = loader.LoadDefault();

        // Assert
        config.LLM.MockMode.Should().BeTrue();
    }

    [Fact]
    public void PIIPatterns_ShouldIncludeCommonPatterns()
    {
        // Arrange
        var loader = new ConfigurationLoader(
            NullLogger<ConfigurationLoader>.Instance,
            new ReviewerConfigurationValidator());
        var config = loader.LoadDefault();

        // Assert
        config.LLM.PIIPatterns.Should().NotBeEmpty();
        config.LLM.PIIPatterns.Should().Contain(p => p.Contains("@")); // Email pattern
    }

    [Theory]
    [InlineData(500)]
    [InlineData(1000)]
    [InlineData(2000)]
    public void MaxTokens_ShouldAcceptValidValues(int tokens)
    {
        // Arrange
        var config = new LLMConfiguration
        {
            MockMode = true,
            MaxTokens = tokens,
            Temperature = 0.7,
            MaxRetries = 3,
            RetryDelayMs = 1000,
            TimeoutSeconds = 30,
            EnablePIIMasking = true,
            PIIPatterns = Array.Empty<string>()
        };
        var validator = new LLMConfigurationValidator();

        // Act
        var result = validator.Validate(config);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}