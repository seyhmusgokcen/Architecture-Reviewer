namespace ArchitectureReviewer.Core.Configuration;

/// <summary>
/// Configuration for embeddings
/// </summary>
public sealed class EmbeddingsConfiguration
{
    public int VectorDimension { get; set; } = 384;
    public string IndexType { get; set; } = "HNSW";
    public required HNSWConfiguration HNSW { get; init; }
    public required string StoragePath { get; init; }
    public int ChunkSize { get; set; } = 512;
    public int ChunkOverlap { get; set; } = 50;
}