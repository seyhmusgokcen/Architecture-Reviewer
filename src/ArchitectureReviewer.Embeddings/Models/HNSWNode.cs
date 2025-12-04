namespace ArchitectureReviewer.Embeddings.Models;

/// <summary>
/// Node in HNSW graph
/// </summary>
public sealed class HNSWNode
{
    public required string Id { get; init; }
    public required int Level { get; init; }
    public required List<string> Neighbors { get; init; }
}