using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Graph.Algorithms;

/// <summary>
/// Tarjan's algorithm for finding strongly connected components
/// </summary>
public sealed class StronglyConnectedComponentsAlgorithm
{
    private readonly DependencyGraph _graph;
    private readonly Dictionary<string, int> _indices = new();
    private readonly Dictionary<string, int> _lowLinks = new();
    private readonly HashSet<string> _onStack = new();
    private readonly Stack<string> _stack = new();
    private readonly List<StronglyConnectedComponent> _components = new();
    private int _index = 0;

    public StronglyConnectedComponentsAlgorithm(DependencyGraph graph)
    {
        _graph = graph ?? throw new ArgumentNullException(nameof(graph));
    }

    public IReadOnlyList<StronglyConnectedComponent> FindComponents()
    {
        foreach (var node in _graph.Nodes)
        {
            if (!_indices.ContainsKey(node.Id))
            {
                StrongConnect(node.Id);
            }
        }

        return _components;
    }

    private void StrongConnect(string nodeId)
    {
        _indices[nodeId] = _index;
        _lowLinks[nodeId] = _index;
        _index++;
        _stack.Push(nodeId);
        _onStack.Add(nodeId);

        var outgoingEdges = _graph.Edges.Where(e => e.SourceId == nodeId).ToList();

        foreach (var edge in outgoingEdges)
        {
            var targetId = edge.TargetId;

            if (!_indices.ContainsKey(targetId))
            {
                StrongConnect(targetId);
                _lowLinks[nodeId] = Math.Min(_lowLinks[nodeId], _lowLinks[targetId]);
            }
            else if (_onStack.Contains(targetId))
            {
                _lowLinks[nodeId] = Math.Min(_lowLinks[nodeId], _indices[targetId]);
            }
        }

        if (_lowLinks[nodeId] == _indices[nodeId])
        {
            var componentNodes = new List<string>();
            string w;

            do
            {
                w = _stack.Pop();
                _onStack.Remove(w);
                componentNodes.Add(w);
            } while (w != nodeId);

            if (componentNodes.Count > 1)
            {
                _components.Add(new StronglyConnectedComponent
                {
                    ComponentId = _components.Count,
                    NodeIds = componentNodes,
                    Size = componentNodes.Count
                });
            }
        }
    }
}