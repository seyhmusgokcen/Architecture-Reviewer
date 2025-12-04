namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Metrics for an ML model
/// </summary>
public sealed class ModelMetrics
{
    public required double Accuracy { get; init; }
    public required double Precision { get; init; }
    public required double Recall { get; init; }
    public required double F1Score { get; init; }
    public required double AucRoc { get; init; }
    public required IReadOnlyDictionary<string, double> PerClassMetrics { get; init; }
}