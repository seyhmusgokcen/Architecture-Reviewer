namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Dependency graph representation
/// </summary>
public sealed class DependencyGraph
{
    public required IReadOnlyList<GraphNode> Nodes { get; init; }
    public required IReadOnlyList<GraphEdge> Edges { get; init; }
    public required IReadOnlyDictionary<string, GraphNode> NodeIndex { get; init; }
}