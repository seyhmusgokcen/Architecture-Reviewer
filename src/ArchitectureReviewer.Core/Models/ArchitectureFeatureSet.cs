namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Feature set for ML classification
/// </summary>
public sealed class ArchitectureFeatureSet
{
    public required string ComponentId { get; init; }
    public required IReadOnlyDictionary<string, double> Features { get; init; }
    public required IReadOnlyList<string> Labels { get; init; }
}