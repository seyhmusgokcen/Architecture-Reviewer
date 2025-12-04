using Microsoft.ML.Data;

namespace ArchitectureReviewer.ML.Models;

/// <summary>
/// Prediction output for severity classification
/// </summary>
public sealed class SeverityClassificationPrediction
{
    [ColumnName("PredictedLabel")]
    public string PredictedSeverity { get; set; } = string.Empty;

    [ColumnName("Score")]
    public float[] Scores { get; set; } = Array.Empty<float>();
}