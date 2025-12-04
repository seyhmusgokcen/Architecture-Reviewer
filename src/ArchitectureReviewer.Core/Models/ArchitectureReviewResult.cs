namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Complete result of an architecture review
/// </summary>
public sealed class ArchitectureReviewResult
{
    public required string SolutionPath { get; init; }
    public required DateTime ReviewTimestamp { get; init; }
    public required TimeSpan Duration { get; init; }
    public required CodeAnalysisResult AnalysisResult { get; init; }
    public required DependencyGraph DependencyGraph { get; init; }
    public required GraphMetrics GraphMetrics { get; init; }
    public required IReadOnlyList<ArchitectureSmell> DetectedSmells { get; init; }
    public required IReadOnlyList<RuleViolation> RuleViolations { get; init; }
    public MLInferenceResult? MLInferenceResult { get; init; }
    public EmbeddingIndex? EmbeddingIndex { get; init; }
    public IReadOnlyList<ArchitectureSuggestion>? Suggestions { get; init; }
    public required OverallHealthScore HealthScore { get; init; }
}