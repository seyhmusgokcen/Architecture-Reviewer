namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Coupling metrics for a node
/// </summary>
public sealed class CouplingMetrics
{
    public required string NodeId { get; init; }
    public required int FanIn { get; init; }
    public required int FanOut { get; init; }
    public required double Instability { get; init; }
    public required double Abstractness { get; init; }
    public required double DistanceFromMainSequence { get; init; }
}
