namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Hotspot prediction from ML model
/// </summary>
public sealed class HotspotPrediction
{
    public required string ComponentId { get; init; }
    public required bool IsHotspot { get; init; }
    public required double RiskScore { get; init; }
    public required IReadOnlyList<string> RiskFactors { get; init; }
}