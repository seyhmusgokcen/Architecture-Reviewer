using ArchitectureReviewer.CLI.Enums;

namespace ArchitectureReviewer.CLI.Models;

/// <summary>
/// Stage execution result
/// </summary>
public sealed class StageResult
{
    public required StageStatus Status { get; init; }
    public required IReadOnlyList<string> Messages { get; init; }
    public required IReadOnlyList<string> Artifacts { get; init; }
}