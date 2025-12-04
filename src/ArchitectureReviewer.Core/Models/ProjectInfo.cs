namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Information about a project in the solution
/// </summary>
public sealed class ProjectInfo
{
    public required string ProjectId { get; init; }
    public required string Name { get; init; }
    public required string FilePath { get; init; }
    public required string TargetFramework { get; init; }
    public required IReadOnlyList<string> ProjectReferences { get; init; }
    public required IReadOnlyList<PackageReference> PackageReferences { get; init; }
}