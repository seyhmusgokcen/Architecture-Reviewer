using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Inheritance relationship between types
/// </summary>
public sealed class InheritanceRelation
{
    public required string DerivedTypeId { get; init; }
    public required string BaseTypeId { get; init; }
    public required InheritanceKind Kind { get; init; }
}