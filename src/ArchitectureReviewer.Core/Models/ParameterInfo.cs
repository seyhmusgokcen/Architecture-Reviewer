namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Information about a method parameter
/// </summary>
public sealed class ParameterInfo
{
    public required string Name { get; init; }
    public required string Type { get; init; }
    public required bool IsOptional { get; init; }
    public required bool HasDefaultValue { get; init; }
}