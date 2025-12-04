namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Similarity match result
/// </summary>
public sealed class SimilarityMatch
{
    public required string ComponentId { get; init; }
    public required string ComponentName { get; init; }
    public required double SimilarityScore { get; init; }
    public required string Reason { get; init; }
}