using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Smell prediction from ML model
/// </summary>
public sealed class SmellPrediction
{
    public required string ComponentId { get; init; }
    public required IReadOnlyList<SmellType> PredictedSmells { get; init; }
    public required IReadOnlyDictionary<SmellType, double> Confidences { get; init; }
}