using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Information about a property
/// </summary>
public sealed class PropertyInfo
{
    public required string PropertyId { get; init; }
    public required string Name { get; init; }
    public required string TypeId { get; init; }
    public required string PropertyType { get; init; }
    public required AccessModifier Accessibility { get; init; }
    public required bool HasGetter { get; init; }
    public required bool HasSetter { get; init; }
    public required bool IsAutoProperty { get; init; }
}