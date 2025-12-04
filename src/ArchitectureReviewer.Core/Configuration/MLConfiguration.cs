namespace ArchitectureReviewer.Core.Configuration;

/// <summary>
/// Configuration for ML models
/// </summary>
public sealed class MLConfiguration
{
    public bool EnableTraining { get; set; } = false;
    public bool EnableInference { get; set; } = true;
    public required string ModelStoragePath { get; init; }
    public required SmellClassifierConfig SmellClassifier { get; init; }
    public required SeverityClassifierConfig SeverityClassifier { get; init; }
    public required HotspotDetectorConfig HotspotDetector { get; init; }
}