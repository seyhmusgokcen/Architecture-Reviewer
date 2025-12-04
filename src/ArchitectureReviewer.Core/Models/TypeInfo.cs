using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Information about a type in the codebase
/// </summary>
public sealed class TypeInfo
{
    public required string TypeId { get; init; }
    public required string FullName { get; init; }
    public required string Namespace { get; init; }
    public required string ProjectId { get; init; }
    public required TypeKind Kind { get; init; }
    public required AccessModifier Accessibility { get; init; }
    public required bool IsAbstract { get; init; }
    public required bool IsSealed { get; init; }
    public required bool IsStatic { get; init; }
    public required bool IsGeneric { get; init; }
    public required IReadOnlyList<string> GenericParameters { get; init; }
    public required IReadOnlyList<string> Interfaces { get; init; }
    public required string? BaseType { get; init; }
    public required IReadOnlyList<AttributeInfo> Attributes { get; init; }
    public required int LineCount { get; init; }
    public required int CyclomaticComplexity { get; init; }
    public required string Layer { get; init; }
}