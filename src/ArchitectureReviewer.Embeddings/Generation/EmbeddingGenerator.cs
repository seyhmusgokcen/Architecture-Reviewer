using System.Security.Cryptography;
using System.Text;
using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Embeddings.Chunking;
using ArchitectureReviewer.Embeddings.Models;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.Embeddings.Generation;

/// <summary>
/// Generates embeddings for code chunks using deterministic hashing
/// </summary>
public sealed class EmbeddingGenerator
{
    private readonly ILogger<EmbeddingGenerator> _logger;
    private readonly EmbeddingsConfiguration _config;

    public EmbeddingGenerator(
        ILogger<EmbeddingGenerator> logger,
        EmbeddingsConfiguration config)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _config = config ?? throw new ArgumentNullException(nameof(config));
    }

    /// <summary>
    /// Generates embeddings for all chunks
    /// </summary>
    public Dictionary<string, float[]> GenerateEmbeddings(IReadOnlyList<CodeChunk> chunks)
    {
        _logger.LogInformation("Generating embeddings for {Count} chunks", chunks.Count);

        var embeddings = new Dictionary<string, float[]>();

        foreach (var chunk in chunks)
        {
            var embedding = GenerateEmbedding(chunk);
            embeddings[chunk.ChunkId] = embedding;
        }

        _logger.LogInformation("Generated {Count} embeddings with dimension {Dim}",
            embeddings.Count, _config.VectorDimension);

        return embeddings;
    }

    /// <summary>
    /// Generates a deterministic embedding vector for a code chunk
    /// Uses semantic hashing with multiple hash functions for dimensionality
    /// </summary>
    private float[] GenerateEmbedding(CodeChunk chunk)
    {
        var embedding = new float[_config.VectorDimension];

        var contentFeatures = ExtractContentFeatures(chunk.Content);
        var structuralFeatures = ExtractStructuralFeatures(chunk);
        var semanticFeatures = ExtractSemanticFeatures(chunk);

        var allFeatures = contentFeatures
            .Concat(structuralFeatures)
            .Concat(semanticFeatures)
            .ToList();

        for (int i = 0; i < _config.VectorDimension; i++)
        {
            var seed = i;
            var hash = ComputeFeatureHash(allFeatures, seed);
            embedding[i] = (float)Math.Tanh(hash / 1000.0);
        }

        Normalize(embedding);

        return embedding;
    }

    private List<string> ExtractContentFeatures(string content)
    {
        var features = new List<string>();

        var tokens = TokenizeCode(content);
        features.AddRange(tokens.Take(50));

        var ngrams = GenerateNGrams(tokens, 2);
        features.AddRange(ngrams.Take(30));

        var keywords = ExtractKeywords(content);
        features.AddRange(keywords);

        return features;
    }

    private List<string> ExtractStructuralFeatures(CodeChunk chunk)
    {
        var features = new List<string>
        {
            $"type:{chunk.ChunkType}",
            $"component:{chunk.ComponentId.Split(':').First()}"
        };

        foreach (var kvp in chunk.Metadata)
        {
            features.Add($"meta:{kvp.Key}:{kvp.Value}");
        }

        return features;
    }

    private List<string> ExtractSemanticFeatures(CodeChunk chunk)
    {
        var features = new List<string>();
        var content = chunk.Content.ToLowerInvariant();

        var semanticPatterns = new Dictionary<string, string[]>
        {
            ["data_access"] = new[] { "repository", "database", "query", "sql", "entity" },
            ["business_logic"] = new[] { "service", "business", "domain", "calculate", "process" },
            ["ui"] = new[] { "controller", "view", "model", "page", "component" },
            ["async"] = new[] { "async", "await", "task", "thread" },
            ["validation"] = new[] { "validate", "check", "verify", "ensure" },
            ["error_handling"] = new[] { "exception", "error", "try", "catch", "throw" }
        };

        foreach (var kvp in semanticPatterns)
        {
            if (kvp.Value.Any(pattern => content.Contains(pattern)))
            {
                features.Add($"semantic:{kvp.Key}");
            }
        }

        return features;
    }

    private List<string> TokenizeCode(string code)
    {
        var tokens = new List<string>();
        var currentToken = new StringBuilder();

        foreach (var ch in code)
        {
            if (char.IsLetterOrDigit(ch) || ch == '_')
            {
                currentToken.Append(ch);
            }
            else if (currentToken.Length > 0)
            {
                var token = currentToken.ToString().ToLowerInvariant();
                if (token.Length >= 2)
                {
                    tokens.Add(token);
                }
                currentToken.Clear();
            }
        }

        if (currentToken.Length > 0)
        {
            tokens.Add(currentToken.ToString().ToLowerInvariant());
        }

        return tokens;
    }

    private List<string> GenerateNGrams(List<string> tokens, int n)
    {
        var ngrams = new List<string>();

        for (int i = 0; i <= tokens.Count - n; i++)
        {
            var ngram = string.Join("_", tokens.Skip(i).Take(n));
            ngrams.Add(ngram);
        }

        return ngrams;
    }

    private List<string> ExtractKeywords(string content)
    {
        var keywords = new[]
        {
            "class", "interface", "struct", "enum", "record",
            "public", "private", "protected", "internal",
            "abstract", "sealed", "static", "virtual", "override",
            "async", "await", "task",
            "get", "set", "add", "remove",
            "namespace", "using",
            "void", "int", "string", "bool", "double", "decimal"
        };

        var contentLower = content.ToLowerInvariant();
        return keywords.Where(k => contentLower.Contains(k)).ToList();
    }

    private double ComputeFeatureHash(List<string> features, int seed)
    {
        var combinedFeatures = string.Join("|", features);
        var bytes = Encoding.UTF8.GetBytes(combinedFeatures + seed);

        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(bytes);

        var hashValue = BitConverter.ToInt64(hash, 0);
        return hashValue;
    }

    private void Normalize(float[] vector)
    {
        var magnitude = Math.Sqrt(vector.Sum(v => v * v));

        if (magnitude > 0)
        {
            for (int i = 0; i < vector.Length; i++)
            {
                vector[i] /= (float)magnitude;
            }
        }
    }
}