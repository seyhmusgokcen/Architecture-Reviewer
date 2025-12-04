using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.LLM.Privacy;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ArchitectureReviewer.Tests.LLM;

public class PIIMaskerTests
{
    [Theory]
    [InlineData("test@example.com", "[EMAIL_REDACTED]")]
    [InlineData("Contact: john.doe@company.com", "Contact: [EMAIL_REDACTED]")]
    public void MaskPII_ShouldMaskEmails(string input, string expected)
    {
        // Arrange
        var config = CreateConfig();
        var masker = new PIIMasker(NullLogger<PIIMasker>.Instance, config);

        // Act
        var result = masker.MaskPII(input);

        // Assert
        result.Should().Contain("[EMAIL_REDACTED]");
    }

    [Theory]
    [InlineData("192.168.1.1", "[IP_REDACTED]")]
    [InlineData("Server at 10.0.0.1", "Server at [IP_REDACTED]")]
    public void MaskPII_ShouldMaskIPAddresses(string input, string expected)
    {
        // Arrange
        var config = CreateConfig();
        var masker = new PIIMasker(NullLogger<PIIMasker>.Instance, config);

        // Act
        var result = masker.MaskPII(input);

        // Assert
        result.Should().Contain("[IP_REDACTED]");
    }

    [Fact]
    public void MaskPII_WithDisabledMasking_ShouldReturnOriginal()
    {
        // Arrange
        var config = CreateConfig();
        config.EnablePIIMasking = false;

        var masker = new PIIMasker(NullLogger<PIIMasker>.Instance, config);
        var input = "test@example.com";

        // Act
        var result = masker.MaskPII(input);

        // Assert
        result.Should().Be(input);
    }

    private LLMConfiguration CreateConfig()
    {
        return new LLMConfiguration
        {
            MockMode = true,
            MaxTokens = 2000,
            Temperature = 0.7,
            MaxRetries = 3,
            RetryDelayMs = 1000,
            TimeoutSeconds = 30,
            EnablePIIMasking = true,
            PIIPatterns = new[]
            {
                @"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b",
                @"\b(?:\d{1,3}\.){3}\d{1,3}\b"
            }
        };
    }
}