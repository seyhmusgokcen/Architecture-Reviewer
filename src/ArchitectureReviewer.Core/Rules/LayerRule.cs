using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Rules;

/// <summary>
/// Layer architecture rule
/// </summary>
public sealed class LayerRule
{
    public required string RuleId { get; init; }
    public required string Name { get; init; }
    public required string LayerName { get; init; }
    public required IReadOnlyList<string> CanDependOn { get; init; }
    public required IReadOnlyList<string> CannotDependOn { get; init; }
    public required IReadOnlyList<string> NamespacePatterns { get; init; }
    public required SeverityLevel ViolationSeverity { get; init; }
}