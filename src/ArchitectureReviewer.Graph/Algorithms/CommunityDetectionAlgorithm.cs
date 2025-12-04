using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Graph.Algorithms;

/// <summary>
/// Louvain-inspired community detection algorithm
/// </summary>
public sealed class CommunityDetectionAlgorithm
{
    private readonly DependencyGraph _graph;
    private const int MaxIterations = 10;

    public CommunityDetectionAlgorithm(DependencyGraph graph)
    {
        _graph = graph ?? throw new ArgumentNullException(nameof(graph));
    }

    public IReadOnlyList<Community> DetectCommunities()
    {
        var typeNodes = _graph.Nodes.Where(n => n.Kind == NodeKind.Type).ToList();

        if (typeNodes.Count == 0)
        {
            return Array.Empty<Community>();
        }

        var nodeToCommunity = typeNodes.ToDictionary(n => n.Id, n => n.Id);
        var improved = true;
        var iteration = 0;

        while (improved && iteration < MaxIterations)
        {
            improved = false;
            iteration++;

            foreach (var node in typeNodes)
            {
                var currentCommunity = nodeToCommunity[node.Id];
                var bestCommunity = currentCommunity;
                var bestModularityGain = 0.0;

                var neighbors = GetNeighbors(node.Id);
                var neighborCommunities = neighbors
                    .Select(n => nodeToCommunity[n])
                    .Distinct()
                    .ToList();

                foreach (var community in neighborCommunities)
                {
                    if (community == currentCommunity) continue;

                    var gain = CalculateModularityGain(
                        node.Id, currentCommunity, community, nodeToCommunity);

                    if (gain > bestModularityGain)
                    {
                        bestModularityGain = gain;
                        bestCommunity = community;
                    }
                }

                if (bestCommunity != currentCommunity)
                {
                    nodeToCommunity[node.Id] = bestCommunity;
                    improved = true;
                }
            }
        }

        return BuildCommunities(nodeToCommunity);
    }

    private double CalculateModularityGain(
        string nodeId,
        string fromCommunity,
        string toCommunity,
        Dictionary<string, string> nodeToCommunity)
    {
        var totalEdges = _graph.Edges.Count(e => e.Kind == EdgeKind.Dependency);
        if (totalEdges == 0) return 0.0;

        var internalEdgesFrom = CountInternalEdges(fromCommunity, nodeToCommunity, nodeId);
        var internalEdgesTo = CountInternalEdges(toCommunity, nodeToCommunity, nodeId);

        var edgesToCommunity = _graph.Edges.Count(e =>
            e.SourceId == nodeId &&
            nodeToCommunity.GetValueOrDefault(e.TargetId) == toCommunity &&
            e.Kind == EdgeKind.Dependency);

        var edgesFromCommunity = _graph.Edges.Count(e =>
            e.SourceId == nodeId &&
            nodeToCommunity.GetValueOrDefault(e.TargetId) == fromCommunity &&
            e.Kind == EdgeKind.Dependency);

        return (internalEdgesTo + edgesToCommunity) - (internalEdgesFrom - edgesFromCommunity);
    }

    private int CountInternalEdges(
        string community,
        Dictionary<string, string> nodeToCommunity,
        string? excludeNode = null)
    {
        return _graph.Edges.Count(e =>
            e.Kind == EdgeKind.Dependency &&
            nodeToCommunity.GetValueOrDefault(e.SourceId) == community &&
            nodeToCommunity.GetValueOrDefault(e.TargetId) == community &&
            e.SourceId != excludeNode &&
            e.TargetId != excludeNode);
    }

    private List<string> GetNeighbors(string nodeId)
    {
        var outgoing = _graph.Edges
            .Where(e => e.SourceId == nodeId && e.Kind == EdgeKind.Dependency)
            .Select(e => e.TargetId);

        var incoming = _graph.Edges
            .Where(e => e.TargetId == nodeId && e.Kind == EdgeKind.Dependency)
            .Select(e => e.SourceId);

        return outgoing.Concat(incoming)
            .Where(id => _graph.NodeIndex.ContainsKey(id))
            .Distinct()
            .ToList();
    }

    private List<Community> BuildCommunities(Dictionary<string, string> nodeToCommunity)
    {
        var communities = nodeToCommunity
            .GroupBy(kvp => kvp.Value)
            .Where(g => g.Count() > 1)
            .Select((g, index) => new Community
            {
                CommunityId = index,
                NodeIds = g.Select(kvp => kvp.Key).ToList(),
                Modularity = CalculateCommunityModularity(g.Select(kvp => kvp.Key).ToList())
            })
            .OrderByDescending(c => c.Modularity)
            .ToList();

        return communities;
    }

    private double CalculateCommunityModularity(List<string> nodeIds)
    {
        var totalEdges = _graph.Edges.Count(e => e.Kind == EdgeKind.Dependency);
        if (totalEdges == 0) return 0.0;

        var internalEdges = _graph.Edges.Count(e =>
            e.Kind == EdgeKind.Dependency &&
            nodeIds.Contains(e.SourceId) &&
            nodeIds.Contains(e.TargetId));

        var externalEdges = _graph.Edges.Count(e =>
            e.Kind == EdgeKind.Dependency &&
            (nodeIds.Contains(e.SourceId) || nodeIds.Contains(e.TargetId)) &&
            !(nodeIds.Contains(e.SourceId) && nodeIds.Contains(e.TargetId)));

        var totalCommunityEdges = internalEdges + externalEdges;
        if (totalCommunityEdges == 0) return 0.0;

        return (double)internalEdges / totalCommunityEdges;
    }
}