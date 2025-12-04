using ArchitectureReviewer.CLI.Enums;

namespace ArchitectureReviewer.CLI.Models;

/// <summary>
/// Pipeline execution result
/// </summary>
public sealed class PipelineResult
{
    public required PipelineStatus Status { get; init; }
    public required IReadOnlyList<PipelineStage> Stages { get; init; }
    public required double Duration { get; init; }
    public required DateTime Timestamp { get; init; }
}