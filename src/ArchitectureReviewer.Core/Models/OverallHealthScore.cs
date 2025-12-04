using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Overall health score of the architecture
/// </summary>
public sealed class OverallHealthScore
{
    public required double Score { get; init; }
    public required HealthGrade Grade { get; init; }
    public required IReadOnlyDictionary<string, double> CategoryScores { get; init; }
}