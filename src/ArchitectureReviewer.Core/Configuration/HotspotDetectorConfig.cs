namespace ArchitectureReviewer.Core.Configuration;

/// <summary>
/// Hotspot detector configuration
/// </summary>
public sealed class HotspotDetectorConfig
{
    public double AnomalyThreshold { get; set; } = 0.85;
    public int KNearestNeighbors { get; set; } = 5;
    public string Algorithm { get; set; } = "RandomizedPca";
}