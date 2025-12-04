using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Embeddings.Models;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.Embeddings.Indexing;

/// <summary>
/// Hierarchical Navigable Small World (HNSW) index implementation
/// </summary>
public sealed class HNSWIndex
{
    private readonly ILogger<HNSWIndex> _logger;
    private readonly HNSWConfiguration _config;
    private readonly Dictionary<string, float[]> _vectors;
    private readonly Dictionary<string, List<HNSWNode>> _layers;
    private readonly Random _random;
    private int _maxLevel;

    public HNSWIndex(ILogger<HNSWIndex> logger, HNSWConfiguration config)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _vectors = new Dictionary<string, float[]>();
        _layers = new Dictionary<string, List<HNSWNode>>();
        _random = new Random(42);
        _maxLevel = 0;
    }

    /// <summary>
    /// Builds the HNSW index from embeddings
    /// </summary>
    public void Build(Dictionary<string, float[]> embeddings)
    {
        _logger.LogInformation("Building HNSW index with {Count} vectors", embeddings.Count);

        foreach (var kvp in embeddings)
        {
            _vectors[kvp.Key] = kvp.Value;
            Insert(kvp.Key, kvp.Value);
        }

        _logger.LogInformation("HNSW index built with {Levels} levels", _maxLevel + 1);
    }

    /// <summary>
    /// Searches for k nearest neighbors
    /// </summary>
    public List<(string id, float distance)> Search(float[] query, int k)
    {
        if (_vectors.Count == 0)
            return new List<(string, float)>();

        var entryPoint = GetRandomEntryPoint();
        var level = _maxLevel;

        var nearest = entryPoint;
        var nearestDistance = ComputeDistance(query, _vectors[entryPoint]);

        while (level > 0)
        {
            var changed = true;
            while (changed)
            {
                changed = false;

                if (!_layers.TryGetValue(nearest, out var nodes))
                    break;

                var levelNodes = nodes.Where(n => n.Level == level).ToList();

                foreach (var neighbor in levelNodes.SelectMany(n => n.Neighbors))
                {
                    var distance = ComputeDistance(query, _vectors[neighbor]);

                    if (distance < nearestDistance)
                    {
                        nearest = neighbor;
                        nearestDistance = distance;
                        changed = true;
                    }
                }
            }

            level--;
        }

        var candidates = new List<(string id, float distance)>();
        var visited = new HashSet<string> { nearest };
        var queue = new PriorityQueue<string, float>();

        queue.Enqueue(nearest, nearestDistance);
        candidates.Add((nearest, nearestDistance));

        while (queue.Count > 0 && candidates.Count < _config.EfSearch)
        {
            var current = queue.Dequeue();

            if (!_layers.TryGetValue(current, out var nodes))
                continue;

            var groundLevelNeighbors = nodes
                .Where(n => n.Level == 0)
                .SelectMany(n => n.Neighbors)
                .Distinct();

            foreach (var neighbor in groundLevelNeighbors)
            {
                if (visited.Contains(neighbor))
                    continue;

                visited.Add(neighbor);

                var distance = ComputeDistance(query, _vectors[neighbor]);

                if (candidates.Count < _config.EfSearch || distance < candidates.Max(c => c.distance))
                {
                    queue.Enqueue(neighbor, distance);
                    candidates.Add((neighbor, distance));

                    if (candidates.Count > _config.EfSearch)
                    {
                        candidates = candidates.OrderBy(c => c.distance).Take(_config.EfSearch).ToList();
                    }
                }
            }
        }

        return candidates
            .OrderBy(c => c.distance)
            .Take(k)
            .ToList();
    }

    private void Insert(string id, float[] vector)
    {
        var level = SelectLevel();

        if (level > _maxLevel)
        {
            _maxLevel = level;
        }

        var nodes = new List<HNSWNode>();

        for (int l = 0; l <= level; l++)
        {
            var neighbors = FindNearestAtLevel(vector, l, _config.M);

            var node = new HNSWNode
            {
                Id = id,
                Level = l,
                Neighbors = neighbors
            };

            nodes.Add(node);

            foreach (var neighborId in neighbors)
            {
                if (_layers.TryGetValue(neighborId, out var neighborNodes))
                {
                    var neighborNode = neighborNodes.FirstOrDefault(n => n.Level == l);
                    if (neighborNode != null && neighborNode.Neighbors.Count < _config.M * 2)
                    {
                        neighborNode.Neighbors.Add(id);
                    }
                }
            }
        }

        _layers[id] = nodes;
    }

    private List<string> FindNearestAtLevel(float[] vector, int level, int count)
    {
        var candidates = new List<(string id, float distance)>();

        foreach (var kvp in _vectors)
        {
            if (!_layers.TryGetValue(kvp.Key, out var nodes))
                continue;

            if (nodes.Any(n => n.Level >= level))
            {
                var distance = ComputeDistance(vector, kvp.Value);
                candidates.Add((kvp.Key, distance));
            }
        }

        return candidates
            .OrderBy(c => c.distance)
            .Take(count)
            .Select(c => c.id)
            .ToList();
    }

    private int SelectLevel()
    {
        var ml = 1.0 / Math.Log(_config.M);
        var randomValue = _random.NextDouble();
        return (int)(-Math.Log(randomValue) * ml);
    }

    private string GetRandomEntryPoint()
    {
        var maxLevelNodes = _layers
            .Where(kvp => kvp.Value.Any(n => n.Level == _maxLevel))
            .Select(kvp => kvp.Key)
            .ToList();

        return maxLevelNodes.Any()
            ? maxLevelNodes[_random.Next(maxLevelNodes.Count)]
            : _vectors.Keys.First();
    }

    private float ComputeDistance(float[] a, float[] b)
    {
        if (a.Length != b.Length)
            throw new ArgumentException("Vector dimensions must match");

        var distance = 0.0f;
        for (int i = 0; i < a.Length; i++)
        {
            var diff = a[i] - b[i];
            distance += diff * diff;
        }

        return (float)Math.Sqrt(distance);
    }
}