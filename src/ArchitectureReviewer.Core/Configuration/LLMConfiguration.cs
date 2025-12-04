namespace ArchitectureReviewer.Core.Configuration;

/// <summary>
/// Configuration for LLM suggestions
/// </summary>
public sealed class LLMConfiguration
{
    public bool MockMode { get; set; } = true;
    public int MaxTokens { get; set; } = 2000;
    public double Temperature { get; set; } = 0.7;
    public int MaxRetries { get; set; } = 3;
    public int RetryDelayMs { get; set; } = 1000;
    public int TimeoutSeconds { get; set; } = 30;
    public bool EnablePIIMasking { get; set; } = true;
    public required IReadOnlyList<string> PIIPatterns { get; init; }
}