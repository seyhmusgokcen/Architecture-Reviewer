using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Graph.Algorithms;

/// <summary>
/// PageRank algorithm for computing architectural stability scores
/// </summary>
public sealed class PageRankAlgorithm
{
    private readonly DependencyGraph _graph;
    private const double DampingFactor = 0.85;
    private const double Tolerance = 0.0001;
    private const int MaxIterations = 100;

    public PageRankAlgorithm(DependencyGraph graph)
    {
        _graph = graph ?? throw new ArgumentNullException(nameof(graph));
    }

    public IReadOnlyDictionary<string, double> ComputePageRank()
    {
        var nodes = _graph.Nodes.Where(n => n.Kind == NodeKind.Type).ToList();

        if (nodes.Count == 0)
        {
            return new Dictionary<string, double>();
        }

        var ranks = new Dictionary<string, double>();
        var newRanks = new Dictionary<string, double>();

        var initialRank = 1.0 / nodes.Count;
        foreach (var node in nodes)
        {
            ranks[node.Id] = initialRank;
            newRanks[node.Id] = 0.0;
        }

        var incomingEdges = BuildIncomingEdgesMap(nodes);
        var outgoingCounts = BuildOutgoingCountsMap(nodes);

        for (int iteration = 0; iteration < MaxIterations; iteration++)
        {
            var maxDelta = 0.0;

            foreach (var node in nodes)
            {
                var rank = (1.0 - DampingFactor) / nodes.Count;

                if (incomingEdges.TryGetValue(node.Id, out var incoming))
                {
                    foreach (var incomingEdge in incoming)
                    {
                        var sourceId = incomingEdge.SourceId;
                        var outgoingCount = outgoingCounts.GetValueOrDefault(sourceId, 1);
                        var weight = incomingEdge.Weight;

                        rank += DampingFactor * (ranks[sourceId] / outgoingCount) * weight;
                    }
                }

                newRanks[node.Id] = rank;
                var delta = Math.Abs(rank - ranks[node.Id]);
                maxDelta = Math.Max(maxDelta, delta);
            }

            (ranks, newRanks) = (newRanks, ranks);

            if (maxDelta < Tolerance)
            {
                break;
            }
        }

        NormalizeRanks(ranks);

        return ranks;
    }

    private Dictionary<string, List<GraphEdge>> BuildIncomingEdgesMap(List<GraphNode> nodes)
    {
        var incomingEdges = new Dictionary<string, List<GraphEdge>>();

        foreach (var node in nodes)
        {
            incomingEdges[node.Id] = new List<GraphEdge>();
        }

        foreach (var edge in _graph.Edges.Where(e => e.Kind == EdgeKind.Dependency))
        {
            if (incomingEdges.ContainsKey(edge.TargetId))
            {
                incomingEdges[edge.TargetId].Add(edge);
            }
        }

        return incomingEdges;
    }

    private Dictionary<string, int> BuildOutgoingCountsMap(List<GraphNode> nodes)
    {
        var outgoingCounts = new Dictionary<string, int>();

        foreach (var node in nodes)
        {
            var count = _graph.Edges.Count(e =>
                e.SourceId == node.Id && e.Kind == EdgeKind.Dependency);

            outgoingCounts[node.Id] = count > 0 ? count : 1;
        }

        return outgoingCounts;
    }

    private void NormalizeRanks(Dictionary<string, double> ranks)
    {
        var sum = ranks.Values.Sum();
        if (sum > 0)
        {
            var keys = ranks.Keys.ToList();
            foreach (var key in keys)
            {
                ranks[key] /= sum;
            }
        }
    }
}