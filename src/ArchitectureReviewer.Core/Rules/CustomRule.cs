using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Rules;

/// <summary>
/// Custom user-defined rule
/// </summary>
public sealed class CustomRule
{
    public required string RuleId { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required string Expression { get; init; }
    public required SeverityLevel ViolationSeverity { get; init; }
}