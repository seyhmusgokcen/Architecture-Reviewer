using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Rule violation result
/// </summary>
public sealed class RuleViolation
{
    public required string RuleId { get; init; }
    public required string RuleName { get; init; }
    public required string Description { get; init; }
    public required SeverityLevel Severity { get; init; }
    public required string ViolatingComponentId { get; init; }
    public required string ViolatingComponentName { get; init; }
    public required IReadOnlyList<string> Evidence { get; init; }
    public required double ComplianceScore { get; init; }
    public required Location Location { get; init; }
}