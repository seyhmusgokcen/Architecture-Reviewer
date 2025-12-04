using Microsoft.ML.Data;

namespace ArchitectureReviewer.ML.Models;

/// <summary>
/// Prediction output for hotspot detection
/// </summary>
public sealed class HotspotDetectionPrediction
{
    [ColumnName("PredictedLabel")]
    public bool IsHotspot { get; set; }

    [ColumnName("Probability")]
    public float Probability { get; set; }

    [ColumnName("Score")]
    public float Score { get; set; }
}