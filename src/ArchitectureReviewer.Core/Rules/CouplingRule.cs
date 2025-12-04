using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Rules;

/// <summary>
/// Coupling constraint rule
/// </summary>
public sealed class CouplingRule
{
    public required string RuleId { get; init; }
    public required string Name { get; init; }
    public required int MaxEfferentCoupling { get; init; }
    public required int MaxAfferentCoupling { get; init; }
    public required double MaxInstability { get; init; }
    public required string Scope { get; init; }
    public required SeverityLevel ViolationSeverity { get; init; }
}