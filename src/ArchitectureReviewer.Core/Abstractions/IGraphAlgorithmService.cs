using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Core.Abstractions;

/// <summary>
/// Service for running graph algorithms
/// </summary>
public interface IGraphAlgorithmService
{
    /// <summary>
    /// Computes all architectural metrics from dependency graph
    /// </summary>
    GraphMetrics ComputeMetrics(DependencyGraph graph);
}