using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Edge in the dependency graph
/// </summary>
public sealed class GraphEdge
{
    public required string SourceId { get; init; }
    public required string TargetId { get; init; }
    public required EdgeKind Kind { get; init; }
    public required double Weight { get; init; }
    public required IReadOnlyDictionary<string, object> Metadata { get; init; }
}