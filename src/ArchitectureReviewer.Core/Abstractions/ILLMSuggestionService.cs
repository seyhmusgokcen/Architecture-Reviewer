using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Core.Abstractions;

/// <summary>
/// Service for generating LLM-based suggestions
/// </summary>
public interface ILLMSuggestionService
{
    /// <summary>
    /// Generates architectural suggestions for detected issues
    /// </summary>
    Task<IReadOnlyList<ArchitectureSuggestion>> GenerateSuggestionsAsync(IReadOnlyList<ArchitectureSmell> smells, IReadOnlyList<RuleViolation> violations, CodeAnalysisResult analysisResult, CancellationToken cancellationToken = default);
}