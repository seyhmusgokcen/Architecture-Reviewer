namespace ArchitectureReviewer.Core.Configuration;

/// <summary>
/// Severity classifier configuration
/// </summary>
public sealed class SeverityClassifierConfig
{
    public int MaxTrainingIterations { get; set; } = 100;
    public double LearningRate { get; set; } = 0.01;
    public int BatchSize { get; set; } = 32;
    public double ValidationSplit { get; set; } = 0.2;
    public string Algorithm { get; set; } = "SdcaMaximumEntropy";
}