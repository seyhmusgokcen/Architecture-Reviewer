using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using ArchitectureReviewer.Graph.Algorithms;
using ArchitectureReviewer.Graph.Metrics;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.Graph;

/// <summary>
/// Service for running graph algorithms and computing architectural metrics
/// </summary>
public sealed class GraphAlgorithmService : IGraphAlgorithmService
{
    private readonly ILogger<GraphAlgorithmService> _logger;

    public GraphAlgorithmService(ILogger<GraphAlgorithmService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public GraphMetrics ComputeMetrics(DependencyGraph graph)
    {
        if (graph == null)
        {
            throw new ArgumentNullException(nameof(graph));
        }

        _logger.LogInformation("Computing graph metrics");

        var density = CalculateDensity(graph);

        _logger.LogDebug("Finding strongly connected components");
        var sccAlgorithm = new StronglyConnectedComponentsAlgorithm(graph);
        var sccs = sccAlgorithm.FindComponents();

        _logger.LogDebug("Detecting cycles");
        var cycleAlgorithm = new CycleDetectionAlgorithm(graph);
        var cycles = cycleAlgorithm.DetectCycles();

        _logger.LogDebug("Computing PageRank");
        var pageRankAlgorithm = new PageRankAlgorithm(graph);
        var pageRankScores = pageRankAlgorithm.ComputePageRank();

        _logger.LogDebug("Computing centrality metrics");
        var centralityAlgorithms = new CentralityAlgorithms(graph);
        var betweennessCentrality = centralityAlgorithms.ComputeBetweennessCentrality();
        var closenessCentrality = centralityAlgorithms.ComputeClosenessCentrality();

        _logger.LogDebug("Computing coupling metrics");
        var couplingCalculator = new CouplingMetricsCalculator(graph);
        var couplingMetrics = couplingCalculator.CalculateMetrics();

        _logger.LogDebug("Detecting communities");
        var communityAlgorithm = new CommunityDetectionAlgorithm(graph);
        var communities = communityAlgorithm.DetectCommunities();

        _logger.LogDebug("Computing architecture entropy");
        var entropy = CalculateArchitectureEntropy(graph, communities);

        _logger.LogDebug("Detecting hotspots");
        var hotspots = DetectHotspots(
            graph,
            pageRankScores,
            betweennessCentrality,
            couplingMetrics,
            cycles);

        _logger.LogInformation(
            "Metrics computed: {SCCs} SCCs, {Cycles} cycles, {Communities} communities, {Hotspots} hotspots",
            sccs.Count, cycles.Count, communities.Count, hotspots.Count);

        return new GraphMetrics
        {
            NodeCount = graph.Nodes.Count,
            EdgeCount = graph.Edges.Count,
            Density = density,
            StronglyConnectedComponents = sccs,
            Cycles = cycles,
            PageRankScores = pageRankScores,
            BetweennessCentrality = betweennessCentrality,
            ClosenessCentrality = closenessCentrality,
            CouplingMetrics = couplingMetrics,
            Communities = communities,
            ArchitectureEntropy = entropy,
            Hotspots = hotspots
        };
    }

    private static double CalculateDensity(DependencyGraph graph)
    {
        var nodeCount = graph.Nodes.Count;
        if (nodeCount <= 1) return 0.0;

        var maxPossibleEdges = nodeCount * (nodeCount - 1);
        return (double)graph.Edges.Count / maxPossibleEdges;
    }

    private static double CalculateArchitectureEntropy(
        DependencyGraph graph,
        IReadOnlyList<Community> communities)
    {
        if (graph.Nodes.Count == 0) return 0.0;

        var communityDistribution = new Dictionary<int, int>();
        var nodesByCommunity = new Dictionary<string, int>();

        for (int i = 0; i < communities.Count; i++)
        {
            communityDistribution[i] = communities[i].NodeIds.Count;
            foreach (var nodeId in communities[i].NodeIds)
            {
                nodesByCommunity[nodeId] = i;
            }
        }

        var typeNodes = graph.Nodes.Where(n => n.Kind == NodeKind.Type).ToList();
        var nodesNotInCommunity = typeNodes.Count - nodesByCommunity.Count;

        if (nodesNotInCommunity > 0)
        {
            communityDistribution[-1] = nodesNotInCommunity;
        }

        var totalNodes = typeNodes.Count;
        var entropy = 0.0;

        foreach (var count in communityDistribution.Values)
        {
            if (count > 0)
            {
                var probability = (double)count / totalNodes;
                entropy -= probability * Math.Log2(probability);
            }
        }

        return entropy;
    }

    private static IReadOnlyList<ArchitectureHotspot> DetectHotspots(
        DependencyGraph graph,
        IReadOnlyDictionary<string, double> pageRankScores,
        IReadOnlyDictionary<string, double> betweennessCentrality,
        IReadOnlyDictionary<string, CouplingMetrics> couplingMetrics,
        IReadOnlyList<DependencyCycle> cycles)
    {
        var hotspots = new List<ArchitectureHotspot>();

        var highCentralityThreshold = GetPercentile(betweennessCentrality.Values, 0.9);
        foreach (var kvp in betweennessCentrality.Where(kvp => kvp.Value > highCentralityThreshold))
        {
            var node = graph.NodeIndex.GetValueOrDefault(kvp.Key);
            if (node == null) continue;

            hotspots.Add(new ArchitectureHotspot
            {
                NodeId = kvp.Key,
                Name = node.Name,
                Kind = HotspotKind.HighCentrality,
                RiskScore = kvp.Value * 100,
                Reason = $"High betweenness centrality ({kvp.Value:F3}) indicates critical architectural role"
            });
        }

        foreach (var kvp in couplingMetrics)
        {
            var metrics = kvp.Value;
            var imbalance = Math.Abs(metrics.FanIn - metrics.FanOut);
            var totalCoupling = metrics.FanIn + metrics.FanOut;

            if (totalCoupling > 15 && imbalance > 10)
            {
                var node = graph.NodeIndex.GetValueOrDefault(kvp.Key);
                if (node == null) continue;

                hotspots.Add(new ArchitectureHotspot
                {
                    NodeId = kvp.Key,
                    Name = node.Name,
                    Kind = HotspotKind.CouplingImbalance,
                    RiskScore = imbalance * 5,
                    Reason = $"Coupling imbalance: FanIn={metrics.FanIn}, FanOut={metrics.FanOut}"
                });
            }

            if (metrics.Instability > 0.8 && metrics.FanIn > 5)
            {
                var node = graph.NodeIndex.GetValueOrDefault(kvp.Key);
                if (node == null) continue;

                hotspots.Add(new ArchitectureHotspot
                {
                    NodeId = kvp.Key,
                    Name = node.Name,
                    Kind = HotspotKind.StabilityRisk,
                    RiskScore = metrics.Instability * 100,
                    Reason = $"High instability ({metrics.Instability:F2}) with {metrics.FanIn} dependents"
                });
            }
        }

        var nodesInCycles = cycles
            .SelectMany(c => c.Path)
            .Distinct()
            .ToHashSet();

        foreach (var nodeId in nodesInCycles)
        {
            var node = graph.NodeIndex.GetValueOrDefault(nodeId);
            if (node == null) continue;

            var participatingCycles = cycles.Count(c => c.Path.Contains(nodeId));
            var maxCycleSeverity = cycles
                .Where(c => c.Path.Contains(nodeId))
                .Max(c => c.Severity);

            hotspots.Add(new ArchitectureHotspot
            {
                NodeId = nodeId,
                Name = node.Name,
                Kind = HotspotKind.CycleParticipant,
                RiskScore = maxCycleSeverity,
                Reason = $"Participates in {participatingCycles} dependency cycle(s)"
            });
        }

        return hotspots
            .GroupBy(h => h.NodeId)
            .Select(g => g.OrderByDescending(h => h.RiskScore).First())
            .OrderByDescending(h => h.RiskScore)
            .ToList();
    }

    private static double GetPercentile(IEnumerable<double> values, double percentile)
    {
        var sorted = values.OrderBy(v => v).ToList();
        if (sorted.Count == 0) return 0.0;

        var index = (int)Math.Ceiling(sorted.Count * percentile) - 1;
        index = Math.Max(0, Math.Min(index, sorted.Count - 1));

        return sorted[index];
    }
}