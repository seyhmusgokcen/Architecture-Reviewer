using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Core.Abstractions;

/// <summary>
/// Service for analyzing code using Roslyn
/// </summary>
public interface ICodeAnalysisService
{
    /// <summary>
    /// Analyzes a workspace and extracts architectural elements
    /// </summary>
    Task<CodeAnalysisResult> AnalyzeWorkspaceAsync(SolutionWorkspace workspace, CancellationToken cancellationToken = default);
}