namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Result of ML model training
/// </summary>
public sealed class MLTrainingResult
{
    public required DateTime TrainingTimestamp { get; init; }
    public required TimeSpan TrainingDuration { get; init; }
    public required ModelMetrics SmellClassificationMetrics { get; init; }
    public required ModelMetrics SeverityClassificationMetrics { get; init; }
    public required ModelMetrics HotspotDetectionMetrics { get; init; }
    public required string SmellModelPath { get; init; }
    public required string SeverityModelPath { get; init; }
    public required string HotspotModelPath { get; init; }
}