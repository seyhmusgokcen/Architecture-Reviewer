using System.Reflection;
using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Information about a method
/// </summary>
public sealed class MethodInfo
{
    public required string MethodId { get; init; }
    public required string Name { get; init; }
    public required string TypeId { get; init; }
    public required AccessModifier Accessibility { get; init; }
    public required bool IsAsync { get; init; }
    public required bool IsStatic { get; init; }
    public required bool IsVirtual { get; init; }
    public required bool IsOverride { get; init; }
    public required int ParameterCount { get; init; }
    public required IReadOnlyList<ParameterInfo> Parameters { get; init; }
    public required string ReturnType { get; init; }
    public required int CyclomaticComplexity { get; init; }
    public required int LineCount { get; init; }
}