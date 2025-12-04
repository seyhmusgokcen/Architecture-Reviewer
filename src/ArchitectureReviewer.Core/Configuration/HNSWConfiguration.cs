namespace ArchitectureReviewer.Core.Configuration;

/// <summary>
/// HNSW index configuration
/// </summary>
public sealed class HNSWConfiguration
{
    public int M { get; set; } = 16;
    public int EfConstruction { get; set; } = 200;
    public int EfSearch { get; set; } = 50;
}