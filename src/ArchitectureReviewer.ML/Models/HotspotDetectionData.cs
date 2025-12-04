using Microsoft.ML.Data;

namespace ArchitectureReviewer.ML.Models;

/// <summary>
/// Input data for hotspot detection model
/// </summary>
public sealed class HotspotDetectionData
{
    [LoadColumn(0)] public float PageRank { get; set; }
    [LoadColumn(1)] public float BetweennessCentrality { get; set; }
    [LoadColumn(2)] public float ClosenessCentrality { get; set; }
    [LoadColumn(3)] public float FanIn { get; set; }
    [LoadColumn(4)] public float FanOut { get; set; }
    [LoadColumn(5)] public float Instability { get; set; }
    [LoadColumn(6)] public float CyclomaticComplexity { get; set; }
    [LoadColumn(7)] public float LineCount { get; set; }
    [LoadColumn(8)] public float MethodCount { get; set; }
    [LoadColumn(9)] public float IsInCycle { get; set; }
    [LoadColumn(10)] public float CycleParticipationCount { get; set; }
    [LoadColumn(11)] public float IsInStronglyConnectedComponent { get; set; }
    [LoadColumn(12)] public float DistanceFromMainSequence { get; set; }
    [LoadColumn(13)] public float Layer { get; set; }
    [LoadColumn(14)] public float CommunitySize { get; set; }
    [LoadColumn(15)] public bool Label { get; set; }
}