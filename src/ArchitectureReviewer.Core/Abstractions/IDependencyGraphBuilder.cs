using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Core.Abstractions;

/// <summary>
/// Service for building dependency graphs from code analysis
/// </summary>
public interface IDependencyGraphBuilder
{
    /// <summary>
    /// Builds a dependency graph from analysis results
    /// </summary>
    DependencyGraph BuildGraph(CodeAnalysisResult analysisResult);
}