using Microsoft.ML.Data;

namespace ArchitectureReviewer.ML.Models;

/// <summary>
/// Input data for severity classification model
/// </summary>
public sealed class SeverityClassificationData
{
    [LoadColumn(0)] public float LineCount { get; set; }
    [LoadColumn(1)] public float CyclomaticComplexity { get; set; }
    [LoadColumn(2)] public float FanIn { get; set; }
    [LoadColumn(3)] public float FanOut { get; set; }
    [LoadColumn(4)] public float Instability { get; set; }
    [LoadColumn(5)] public float IsInCycle { get; set; }
    [LoadColumn(6)] public float CycleParticipationCount { get; set; }
    [LoadColumn(7)] public float HotspotRiskScore { get; set; }
    [LoadColumn(8)] public float PageRank { get; set; }
    [LoadColumn(9)] public float BetweennessCentrality { get; set; }
    [LoadColumn(10)] public float MethodCount { get; set; }
    [LoadColumn(11)] public float DistanceFromMainSequence { get; set; }
    [LoadColumn(12)] public float Layer { get; set; }
    [LoadColumn(13)] public float IsDomainLayer { get; set; }
    [LoadColumn(14)] public float MaxMethodComplexity { get; set; }

    [LoadColumn(15)] public string Label { get; set; } = string.Empty;
}