using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Core.Abstractions;

/// <summary>
/// Service for detecting architecture smells
/// </summary>
public interface IArchitectureSmellDetector
{
    /// <summary>
    /// Detects architecture smells using analysis and graph data
    /// </summary>
    Task<IReadOnlyList<ArchitectureSmell>> DetectSmellsAsync(CodeAnalysisResult analysisResult, DependencyGraph graph, GraphMetrics metrics, CancellationToken cancellationToken = default);
}