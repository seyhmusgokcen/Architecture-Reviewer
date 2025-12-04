using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Severity prediction from ML model
/// </summary>
public sealed class SeverityPrediction
{
    public required string ComponentId { get; init; }
    public required SeverityLevel PredictedSeverity { get; init; }
    public required double Confidence { get; init; }
    public required bool IsAnomaly { get; init; }
}