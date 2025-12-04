using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Node in the dependency graph
/// </summary>
public sealed class GraphNode
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required NodeKind Kind { get; init; }
    public required string Layer { get; init; }
    public required IReadOnlyDictionary<string, object> Metadata { get; init; }
}