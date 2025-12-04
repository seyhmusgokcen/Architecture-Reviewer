using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.LLM.Privacy;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class TokenBudgetManagerTests
{
    [Theory]
    [InlineData("Hello world", 2)]
    [InlineData("This is a longer sentence with more words", 10)]
    public void EstimateTokenCount_ShouldReturnReasonableEstimate(string text, int expectedMin)
    {
        // Arrange
        var config = CreateConfig();
        var manager = new TokenBudgetManager(NullLogger<TokenBudgetManager>.Instance, config);

        // Act
        var count = manager.EstimateTokenCount(text);

        // Assert
        count.Should().BeGreaterOrEqualTo(expectedMin);
    }

    [Fact]
    public void IsWithinBudget_WithSmallText_ShouldReturnTrue()
    {
        // Arrange
        var config = CreateConfig();
        var manager = new TokenBudgetManager(NullLogger<TokenBudgetManager>.Instance, config);
        var text = "Short text";

        // Act
        var result = manager.IsWithinBudget(text);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void TruncateToFit_WithLongText_ShouldTruncate()
    {
        // Arrange
        var config = CreateConfig();
        config.MaxTokens = 100;

        var manager = new TokenBudgetManager(NullLogger<TokenBudgetManager>.Instance, config);
        var longText = string.Join(" ", Enumerable.Repeat("word", 500));

        // Act
        var result = manager.TruncateToFit(longText);

        // Assert
        result.Length.Should().BeLessThan(longText.Length);
        result.Should().Contain("truncated");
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
            PIIPatterns = Array.Empty<string>()
        };
    }
}