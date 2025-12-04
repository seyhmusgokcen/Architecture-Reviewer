using Microsoft.ML.Data;

namespace ArchitectureReviewer.ML.Models;

/// <summary>
/// Prediction output for smell classification
/// </summary>
public sealed class SmellClassificationPrediction
{
    [ColumnName("PredictedLabel")]
    public string PredictedSmell { get; set; } = string.Empty;

    [ColumnName("Score")]
    public float[] Scores { get; set; } = Array.Empty<float>();
}