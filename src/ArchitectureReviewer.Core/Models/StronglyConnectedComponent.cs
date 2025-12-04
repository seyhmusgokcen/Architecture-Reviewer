namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Strongly connected component in the graph
/// </summary>
public sealed class StronglyConnectedComponent
{
    public required int ComponentId { get; init; }
    public required IReadOnlyList<string> NodeIds { get; init; }
    public required int Size { get; init; }
}