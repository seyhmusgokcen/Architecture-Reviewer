using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Graph.Algorithms;

/// <summary>
/// Algorithms for computing various centrality metrics
/// </summary>
public sealed class CentralityAlgorithms
{
    private readonly DependencyGraph _graph;

    public CentralityAlgorithms(DependencyGraph graph)
    {
        _graph = graph ?? throw new ArgumentNullException(nameof(graph));
    }

    /// <summary>
    /// Computes betweenness centrality for all nodes
    /// </summary>
    public IReadOnlyDictionary<string, double> ComputeBetweennessCentrality()
    {
        var nodes = _graph.Nodes.Where(n => n.Kind == NodeKind.Type).ToList();
        var centrality = nodes.ToDictionary(n => n.Id, n => 0.0);

        foreach (var source in nodes)
        {
            var stack = new Stack<string>();
            var paths = nodes.ToDictionary(n => n.Id, n => new List<string>());
            var sigma = nodes.ToDictionary(n => n.Id, n => 0.0);
            sigma[source.Id] = 1.0;
            var distance = nodes.ToDictionary(n => n.Id, n => -1.0);
            distance[source.Id] = 0.0;

            var queue = new Queue<string>();
            queue.Enqueue(source.Id);

            while (queue.Count > 0)
            {
                var v = queue.Dequeue();
                stack.Push(v);

                var neighbors = GetNeighbors(v);
                foreach (var w in neighbors)
                {
                    if (distance[w] < 0)
                    {
                        queue.Enqueue(w);
                        distance[w] = distance[v] + 1;
                    }

                    if (Math.Abs(distance[w] - (distance[v] + 1)) < 0.001)
                    {
                        sigma[w] += sigma[v];
                        paths[w].Add(v);
                    }
                }
            }

            var delta = nodes.ToDictionary(n => n.Id, n => 0.0);

            while (stack.Count > 0)
            {
                var w = stack.Pop();
                foreach (var v in paths[w])
                {
                    delta[v] += (sigma[v] / sigma[w]) * (1.0 + delta[w]);
                }

                if (w != source.Id)
                {
                    centrality[w] += delta[w];
                }
            }
        }

        NormalizeCentrality(centrality, nodes.Count);
        return centrality;
    }

    /// <summary>
    /// Computes closeness centrality for all nodes
    /// </summary>
    public IReadOnlyDictionary<string, double> ComputeClosenessCentrality()
    {
        var nodes = _graph.Nodes.Where(n => n.Kind == NodeKind.Type).ToList();
        var centrality = new Dictionary<string, double>();

        foreach (var node in nodes)
        {
            var distances = ComputeShortestPaths(node.Id);
            var reachableNodes = distances.Values.Count(d => d > 0 && d < double.MaxValue);

            if (reachableNodes > 0)
            {
                var totalDistance = distances.Values.Where(d => d > 0 && d < double.MaxValue).Sum();
                centrality[node.Id] = reachableNodes / totalDistance;
            }
            else
            {
                centrality[node.Id] = 0.0;
            }
        }

        return centrality;
    }

    private Dictionary<string, double> ComputeShortestPaths(string sourceId)
    {
        var nodes = _graph.Nodes.Where(n => n.Kind == NodeKind.Type).ToList();
        var distances = nodes.ToDictionary(n => n.Id, n => double.MaxValue);
        distances[sourceId] = 0.0;

        var queue = new Queue<string>();
        queue.Enqueue(sourceId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            var currentDistance = distances[current];

            var neighbors = GetNeighbors(current);
            foreach (var neighbor in neighbors)
            {
                var newDistance = currentDistance + 1;
                if (newDistance < distances[neighbor])
                {
                    distances[neighbor] = newDistance;
                    queue.Enqueue(neighbor);
                }
            }
        }

        return distances;
    }

    private List<string> GetNeighbors(string nodeId)
    {
        return _graph.Edges
            .Where(e => e.SourceId == nodeId && e.Kind == EdgeKind.Dependency)
            .Select(e => e.TargetId)
            .Where(id => _graph.NodeIndex.ContainsKey(id))
            .Distinct()
            .ToList();
    }

    private void NormalizeCentrality(Dictionary<string, double> centrality, int nodeCount)
    {
        if (nodeCount <= 2) return;

        var normalizationFactor = (nodeCount - 1) * (nodeCount - 2) / 2.0;

        var keys = centrality.Keys.ToList();
        foreach (var key in keys)
        {
            centrality[key] /= normalizationFactor;
        }
    }
}