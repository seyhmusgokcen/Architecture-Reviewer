using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Graph.Metrics;

/// <summary>
/// Calculates coupling metrics for graph nodes
/// </summary>
public sealed class CouplingMetricsCalculator
{
    private readonly DependencyGraph _graph;

    public CouplingMetricsCalculator(DependencyGraph graph)
    {
        _graph = graph ?? throw new ArgumentNullException(nameof(graph));
    }

    public IReadOnlyDictionary<string, CouplingMetrics> CalculateMetrics()
    {
        var typeNodes = _graph.Nodes.Where(n => n.Kind == NodeKind.Type).ToList();
        var metrics = new Dictionary<string, CouplingMetrics>();

        foreach (var node in typeNodes)
        {
            var fanIn = CalculateFanIn(node.Id);
            var fanOut = CalculateFanOut(node.Id);
            var instability = CalculateInstability(fanIn, fanOut);
            var abstractness = CalculateAbstractness(node);
            var distance = CalculateDistanceFromMainSequence(instability, abstractness);

            metrics[node.Id] = new CouplingMetrics
            {
                NodeId = node.Id,
                FanIn = fanIn,
                FanOut = fanOut,
                Instability = instability,
                Abstractness = abstractness,
                DistanceFromMainSequence = distance
            };
        }

        return metrics;
    }

    private int CalculateFanIn(string nodeId)
    {
        return _graph.Edges
            .Count(e => e.TargetId == nodeId && e.Kind == EdgeKind.Dependency);
    }

    private int CalculateFanOut(string nodeId)
    {
        return _graph.Edges
            .Count(e => e.SourceId == nodeId && e.Kind == EdgeKind.Dependency);
    }

    private double CalculateInstability(int fanIn, int fanOut)
    {
        var totalCoupling = fanIn + fanOut;
        if (totalCoupling == 0) return 0.0;

        return (double)fanOut / totalCoupling;
    }

    private double CalculateAbstractness(GraphNode node)
    {
        if (node.Metadata.TryGetValue("Kind", out var kindObj) &&
            kindObj is string kind)
        {
            if (kind == "Interface") return 1.0;

            if (node.Metadata.TryGetValue("IsAbstract", out var isAbstractObj) &&
                isAbstractObj is bool isAbstract && isAbstract)
            {
                return 0.8;
            }
        }

        return 0.0;
    }

    private double CalculateDistanceFromMainSequence(double instability, double abstractness)
    {
        return Math.Abs(abstractness + instability - 1.0);
    }
}