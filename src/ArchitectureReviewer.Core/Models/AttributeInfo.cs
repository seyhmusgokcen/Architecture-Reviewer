namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Attribute information
/// </summary>
public sealed class AttributeInfo
{
    public required string AttributeType { get; init; }
    public required IReadOnlyDictionary<string, object> Arguments { get; init; }
}