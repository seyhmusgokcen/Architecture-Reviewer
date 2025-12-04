using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.Models;
using ArchitectureReviewer.Embeddings.Chunking;
using ArchitectureReviewer.Embeddings.Generation;
using ArchitectureReviewer.Embeddings.Indexing;
using ArchitectureReviewer.Embeddings.Storage;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.Embeddings;

/// <summary>
/// Main service for building embeddings and similarity search
/// </summary>
public sealed class EmbeddingService : IEmbeddingService
{
    private readonly ILogger<EmbeddingService> _logger;
    private readonly ILoggerFactory _loggerFactory;
    private readonly EmbeddingsConfiguration _config;
    private readonly CodeChunker _chunker;
    private readonly EmbeddingGenerator _generator;

    public EmbeddingService(ILogger<EmbeddingService> logger, ILoggerFactory loggerFactory, EmbeddingsConfiguration config, CodeChunker chunker, EmbeddingGenerator generator)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _chunker = chunker ?? throw new ArgumentNullException(nameof(chunker));
        _generator = generator ?? throw new ArgumentNullException(nameof(generator));
    }

    public async Task<EmbeddingIndex> BuildIndexAsync(CodeAnalysisResult analysisResult, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Building embeddings index");

        var chunks = _chunker.ExtractChunks(analysisResult);

        _logger.LogInformation("Generating embeddings for {Count} chunks", chunks.Count);
        var embeddings = _generator.GenerateEmbeddings(chunks);

        object? indexHandle = null;

        if (_config.IndexType == "HNSW")
        {
            _logger.LogInformation("Building HNSW index");
            var hnswIndex = new HNSWIndex(_loggerFactory.CreateLogger<HNSWIndex>(), _config.HNSW);

            hnswIndex.Build(embeddings);
            indexHandle = hnswIndex;
        }
        else if (_config.IndexType == "SQLite")
        {
            _logger.LogInformation("Building SQLite vector store");
            var storagePath = Path.Combine(_config.StoragePath, "vectors.db");
            var sqliteStore = new SQLiteVectorStore(_loggerFactory.CreateLogger<SQLiteVectorStore>(), storagePath);

            await sqliteStore.InitializeAsync(cancellationToken);

            var metadata = chunks.ToDictionary( c => c.ChunkId, c => (c.ComponentId, c.ComponentName));

            await sqliteStore.StoreEmbeddingsAsync(embeddings, metadata, cancellationToken);
            indexHandle = sqliteStore;
        }

        var index = new EmbeddingIndex
        {
            IndexId = Guid.NewGuid().ToString(),
            CreatedAt = DateTime.UtcNow,
            VectorDimension = _config.VectorDimension,
            ComponentCount = analysisResult.Types.Count,
            Embeddings = embeddings,
            IndexHandle = indexHandle
        };

        _logger.LogInformation("Embeddings index built: {Components} components, {Chunks} chunks, {Dimension}D vectors", index.ComponentCount, embeddings.Count, index.VectorDimension);

        return index;
    }

    public async Task<IReadOnlyList<SimilarityMatch>> FindSimilarAsync(string componentId, EmbeddingIndex index, int topK = 10, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Finding similar components to {ComponentId}", componentId);

        if (!index.Embeddings.TryGetValue(componentId, out var queryVector))
        {
            _logger.LogWarning("Component {ComponentId} not found in index", componentId);
            return Array.Empty<SimilarityMatch>();
        }

        List<(string id, float distance)> results;

        if (index.IndexHandle is HNSWIndex hnswIndex)
        {
            results = hnswIndex.Search(queryVector, topK + 1);
        }
        else if (index.IndexHandle is SQLiteVectorStore sqliteStore)
        {
            var sqliteResults = await sqliteStore.FindSimilarAsync(
                queryVector, topK + 1, cancellationToken);

            results = sqliteResults
                .Select(r => (r.id, distance: 1.0f - r.similarity))
                .ToList();
        }
        else
        {
            results = BruteForceSearch(queryVector, index.Embeddings, topK + 1);
        }

        var matches = results
            .Where(r => r.id != componentId)
            .Take(topK)
            .Select(r => new SimilarityMatch
            {
                ComponentId = r.id,
                ComponentName = ExtractComponentName(r.id),
                SimilarityScore = 1.0 - r.distance,
                Reason = GenerateSimilarityReason(r.distance)
            })
            .ToList();

        _logger.LogDebug("Found {Count} similar components", matches.Count);

        return matches;
    }

    private List<(string id, float distance)> BruteForceSearch(float[] query, IReadOnlyDictionary<string, float[]> embeddings, int topK)
    {
        var results = new List<(string id, float distance)>();

        foreach (var kvp in embeddings)
        {
            var distance = ComputeEuclideanDistance(query, kvp.Value);
            results.Add((kvp.Key, distance));
        }

        return results
            .OrderBy(r => r.distance)
            .Take(topK)
            .ToList();
    }

    private float ComputeEuclideanDistance(float[] a, float[] b)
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

    private string ExtractComponentName(string chunkId)
    {
        var parts = chunkId.Split(':');
        return parts.Length > 0 ? parts[0].Split('.').Last() : chunkId;
    }

    private string GenerateSimilarityReason(float distance)
    {
        if (distance < 0.1)
            return "Very similar architectural structure and semantics";
        else if (distance < 0.3)
            return "Similar design patterns and code structure";
        else if (distance < 0.5)
            return "Related architectural concerns";
        else
            return "Some structural similarities";
    }
}