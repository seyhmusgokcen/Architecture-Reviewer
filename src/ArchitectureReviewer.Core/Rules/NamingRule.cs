using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Rules;

/// <summary>
/// Naming convention rule
/// </summary>
public sealed class NamingRule
{
    public required string RuleId { get; init; }
    public required string Name { get; init; }
    public required string Pattern { get; init; }
    public required string Target { get; init; }
    public required bool IsRegex { get; init; }
    public required SeverityLevel ViolationSeverity { get; init; }
}