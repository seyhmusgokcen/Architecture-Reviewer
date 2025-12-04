namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Represents a loaded solution workspace
/// </summary>
public sealed class SolutionWorkspace
{
    public required string SolutionPath { get; init; }
    public required string SolutionName { get; init; }
    public required IReadOnlyList<ProjectInfo> Projects { get; init; }
    public required object RoslynWorkspace { get; init; }
}
