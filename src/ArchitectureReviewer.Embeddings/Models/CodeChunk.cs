using ArchitectureReviewer.Embeddings.Enums;

namespace ArchitectureReviewer.Embeddings.Models;

/// <summary>
/// Represents a code chunk for embedding
/// </summary>
public sealed class CodeChunk
{
    public required string ChunkId { get; init; }
    public required string ComponentId { get; init; }
    public required string ComponentName { get; init; }
    public required ChunkType ChunkType { get; init; }
    public required string Content { get; init; }
    public required IReadOnlyDictionary<string, object> Metadata { get; init; }
}