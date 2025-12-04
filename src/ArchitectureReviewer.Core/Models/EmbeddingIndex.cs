namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Embedding index for similarity search
/// </summary>
public sealed class EmbeddingIndex
{
    public required string IndexId { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required int VectorDimension { get; init; }
    public required int ComponentCount { get; init; }
    public required IReadOnlyDictionary<string, float[]> Embeddings { get; init; }
    public required object? IndexHandle { get; init; }
}
