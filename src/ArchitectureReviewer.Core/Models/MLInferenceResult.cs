namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Result of ML inference
/// </summary>
public sealed class MLInferenceResult
{
    public required IReadOnlyList<SmellPrediction> SmellPredictions { get; init; }
    public required IReadOnlyList<SeverityPrediction> SeverityPredictions { get; init; }
    public required IReadOnlyList<HotspotPrediction> HotspotPredictions { get; init; }
}
