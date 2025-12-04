using Microsoft.ML.Data;

namespace ArchitectureReviewer.ML.Models;

/// <summary>
/// Input data for smell classification model
/// </summary>
public sealed class SmellClassificationData
{
    [LoadColumn(0)] public float LineCount { get; set; }
    [LoadColumn(1)] public float CyclomaticComplexity { get; set; }
    [LoadColumn(2)] public float MethodCount { get; set; }
    [LoadColumn(3)] public float PropertyCount { get; set; }
    [LoadColumn(4)] public float FanIn { get; set; }
    [LoadColumn(5)] public float FanOut { get; set; }
    [LoadColumn(6)] public float Instability { get; set; }
    [LoadColumn(7)] public float PageRank { get; set; }
    [LoadColumn(8)] public float BetweennessCentrality { get; set; }
    [LoadColumn(9)] public float IsInCycle { get; set; }
    [LoadColumn(10)] public float AvgMethodComplexity { get; set; }
    [LoadColumn(11)] public float MaxMethodComplexity { get; set; }
    [LoadColumn(12)] public float InterfaceCount { get; set; }
    [LoadColumn(13)] public float AvgMethodLength { get; set; }
    [LoadColumn(14)] public float UsesReflection { get; set; }
    [LoadColumn(15)] public float IOOperationCount { get; set; }
    [LoadColumn(16)] public float Layer { get; set; }
    [LoadColumn(17)] public float MethodVerbDiversity { get; set; }
    [LoadColumn(18)] public float DistanceFromMainSequence { get; set; }
    [LoadColumn(19)] public float CommunitySize { get; set; }
    [LoadColumn(20)] public string Label { get; set; } = string.Empty;
}