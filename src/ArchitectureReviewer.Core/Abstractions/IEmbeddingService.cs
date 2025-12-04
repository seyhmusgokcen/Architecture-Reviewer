using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Core.Abstractions;

/// <summary>
/// Service for computing embeddings and similarity
/// </summary>
public interface IEmbeddingService
{
    /// <summary>
    /// Builds embeddings index from code components
    /// </summary>
    Task<EmbeddingIndex> BuildIndexAsync(CodeAnalysisResult analysisResult, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds similar architectural components
    /// </summary>
    Task<IReadOnlyList<SimilarityMatch>> FindSimilarAsync(string componentId, EmbeddingIndex index, int topK = 10, CancellationToken cancellationToken = default);
}