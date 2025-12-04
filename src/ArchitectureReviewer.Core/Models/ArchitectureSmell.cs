using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Detected architecture smell
/// </summary>
public sealed class ArchitectureSmell
{
    public required string SmellId { get; init; }
    public required SmellType Type { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required SeverityLevel Severity { get; init; }
    public required string AffectedComponentId { get; init; }
    public required string AffectedComponentName { get; init; }
    public required IReadOnlyList<string> Evidence { get; init; }
    public required IReadOnlyDictionary<string, object> Metrics { get; init; }
    public required Location Location { get; init; }
}