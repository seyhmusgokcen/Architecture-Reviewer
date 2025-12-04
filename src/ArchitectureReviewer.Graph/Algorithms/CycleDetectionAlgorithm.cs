using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Graph.Algorithms;

/// <summary>
/// DFS-based cycle detection algorithm
/// </summary>
public sealed class CycleDetectionAlgorithm
{
    private readonly DependencyGraph _graph;
    private readonly HashSet<string> _visited = new();
    private readonly HashSet<string> _recursionStack = new();
    private readonly List<DependencyCycle> _cycles = new();
    private readonly List<string> _currentPath = new();

    public CycleDetectionAlgorithm(DependencyGraph graph)
    {
        _graph = graph ?? throw new ArgumentNullException(nameof(graph));
    }

    public IReadOnlyList<DependencyCycle> DetectCycles()
    {
        foreach (var node in _graph.Nodes.Where(n => n.Kind == NodeKind.Type))
        {
            if (!_visited.Contains(node.Id))
            {
                DetectCyclesFromNode(node.Id);
            }
        }

        return _cycles
            .OrderByDescending(c => c.Severity)
            .ThenByDescending(c => c.Depth)
            .ToList();
    }

    private bool DetectCyclesFromNode(string nodeId)
    {
        _visited.Add(nodeId);
        _recursionStack.Add(nodeId);
        _currentPath.Add(nodeId);

        var outgoingEdges = _graph.Edges
            .Where(e => e.SourceId == nodeId && e.Kind == EdgeKind.Dependency)
            .ToList();

        foreach (var edge in outgoingEdges)
        {
            var targetId = edge.TargetId;

            if (!_visited.Contains(targetId))
            {
                if (DetectCyclesFromNode(targetId))
                {
                    return true;
                }
            }
            else if (_recursionStack.Contains(targetId))
            {
                var cycleStartIndex = _currentPath.IndexOf(targetId);
                var cyclePath = _currentPath.Skip(cycleStartIndex).ToList();
                cyclePath.Add(targetId);

                var depth = cyclePath.Count - 1;
                var severity = CalculateCycleSeverity(cyclePath, depth);

                _cycles.Add(new DependencyCycle
                {
                    Path = cyclePath,
                    Depth = depth,
                    Severity = severity
                });
            }
        }

        _recursionStack.Remove(nodeId);
        _currentPath.Remove(nodeId);
        return false;
    }

    private double CalculateCycleSeverity(List<string> cyclePath, int depth)
    {
        var baseSeverity = depth * 10.0;

        var edgeWeights = 0.0;
        for (int i = 0; i < cyclePath.Count - 1; i++)
        {
            var edge = _graph.Edges.FirstOrDefault(e =>
                e.SourceId == cyclePath[i] && e.TargetId == cyclePath[i + 1]);

            if (edge != null)
            {
                edgeWeights += edge.Weight;
            }
        }

        var layerViolations = CountLayerViolations(cyclePath);

        return baseSeverity + edgeWeights + (layerViolations * 15.0);
    }

    private int CountLayerViolations(List<string> cyclePath)
    {
        int violations = 0;

        for (int i = 0; i < cyclePath.Count - 1; i++)
        {
            var sourceNode = _graph.NodeIndex.GetValueOrDefault(cyclePath[i]);
            var targetNode = _graph.NodeIndex.GetValueOrDefault(cyclePath[i + 1]);

            if (sourceNode != null && targetNode != null)
            {
                if (IsLayerViolation(sourceNode.Layer, targetNode.Layer))
                {
                    violations++;
                }
            }
        }

        return violations;
    }

    private static bool IsLayerViolation(string sourceLayer, string targetLayer)
    {
        var layerHierarchy = new Dictionary<string, int>
        {
            ["Presentation"] = 4,
            ["Application"] = 3,
            ["Domain"] = 2,
            ["Infrastructure"] = 1,
            ["Unknown"] = 0
        };

        var sourceLevel = layerHierarchy.GetValueOrDefault(sourceLayer, 0);
        var targetLevel = layerHierarchy.GetValueOrDefault(targetLayer, 0);

        return sourceLevel < targetLevel && sourceLayer != "Unknown" && targetLayer != "Unknown";
    }
}