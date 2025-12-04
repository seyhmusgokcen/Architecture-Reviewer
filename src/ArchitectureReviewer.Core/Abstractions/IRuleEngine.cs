using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Core.Abstractions;

/// <summary>
/// Service for evaluating architecture compliance rules
/// </summary>
public interface IRuleEngine
{
    /// <summary>
    /// Evaluates all configured rules against the architecture
    /// </summary>
    Task<IReadOnlyList<RuleViolation>> EvaluateRulesAsync(CodeAnalysisResult analysisResult, DependencyGraph graph, GraphMetrics metrics, CancellationToken cancellationToken = default);
}