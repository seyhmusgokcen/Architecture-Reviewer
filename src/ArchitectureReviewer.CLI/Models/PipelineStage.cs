using ArchitectureReviewer.CLI.Enums;

namespace ArchitectureReviewer.CLI.Models;

/// <summary>
/// Individual pipeline stage
/// </summary>
public sealed class PipelineStage
{
    public required string Name { get; init; }
    public required StageStatus Status { get; init; }
    public required TimeSpan Duration { get; init; }
    public required IReadOnlyList<string> Messages { get; init; }
    public required IReadOnlyList<string> Artifacts { get; init; }
}