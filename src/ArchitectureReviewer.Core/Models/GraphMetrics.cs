namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Graph metrics computed by algorithms
/// </summary>
public sealed class GraphMetrics
{
    public required int NodeCount { get; init; }
    public required int EdgeCount { get; init; }
    public required double Density { get; init; }
    public required IReadOnlyList<StronglyConnectedComponent> StronglyConnectedComponents { get; init; }
    public required IReadOnlyList<DependencyCycle> Cycles { get; init; }
    public required IReadOnlyDictionary<string, double> PageRankScores { get; init; }
    public required IReadOnlyDictionary<string, double> BetweennessCentrality { get; init; }
    public required IReadOnlyDictionary<string, double> ClosenessCentrality { get; init; }
    public required IReadOnlyDictionary<string, CouplingMetrics> CouplingMetrics { get; init; }
    public required IReadOnlyList<Community> Communities { get; init; }
    public required double ArchitectureEntropy { get; init; }
    public required IReadOnlyList<ArchitectureHotspot> Hotspots { get; init; }
}