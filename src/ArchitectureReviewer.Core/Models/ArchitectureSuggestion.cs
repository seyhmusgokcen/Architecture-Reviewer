namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// LLM-generated architecture suggestion
/// </summary>
public sealed class ArchitectureSuggestion
{
    public required string SuggestionId { get; init; }
    public required string RelatedSmellId { get; init; }
    public required string Title { get; init; }
    public required string Explanation { get; init; }
    public required string ProposedSolution { get; init; }
    public required string? UnifiedDiffPatch { get; init; }
    public required IReadOnlyList<string> Evidence { get; init; }
    public required double ConfidenceScore { get; init; }
    public required IReadOnlyList<string> AlternativeApproaches { get; init; }
}