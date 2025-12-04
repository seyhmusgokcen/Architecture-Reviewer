using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Dependency relationship between types
/// </summary>
public sealed class DependencyRelation
{
    public required string SourceTypeId { get; init; }
    public required string TargetTypeId { get; init; }
    public required DependencyKind Kind { get; init; }
    public required int Weight { get; init; }
}