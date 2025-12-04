using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.Models;
using ArchitectureReviewer.Embeddings.Enums;
using ArchitectureReviewer.Embeddings.Models;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.Embeddings.Chunking;

/// <summary>
/// Chunks code into semantic units for embedding
/// </summary>
public sealed class CodeChunker
{
    private readonly ILogger<CodeChunker> _logger;
    private readonly EmbeddingsConfiguration _config;

    public CodeChunker(ILogger<CodeChunker> logger, EmbeddingsConfiguration config)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _config = config ?? throw new ArgumentNullException(nameof(config));
    }

    /// <summary>
    /// Extracts code chunks from analysis results
    /// </summary>
    public IReadOnlyList<CodeChunk> ExtractChunks(CodeAnalysisResult analysisResult)
    {
        _logger.LogInformation("Extracting code chunks for embedding");

        var chunks = new List<CodeChunk>();

        foreach (var type in analysisResult.Types)
        {
            var typeChunks = ExtractTypeChunks(type, analysisResult);
            chunks.AddRange(typeChunks);
        }

        _logger.LogInformation("Extracted {Count} code chunks", chunks.Count);

        return chunks;
    }

    private List<CodeChunk> ExtractTypeChunks(TypeInfo type, CodeAnalysisResult analysisResult)
    {
        var chunks = new List<CodeChunk>();

        var typeText = BuildTypeText(type, analysisResult);

        if (typeText.Length <= _config.ChunkSize)
        {
            chunks.Add(new CodeChunk
            {
                ChunkId = $"{type.TypeId}:full",
                ComponentId = type.TypeId,
                ComponentName = type.FullName,
                ChunkType = ChunkType.TypeDefinition,
                Content = typeText,
                Metadata = new Dictionary<string, object>
                {
                    ["TypeKind"] = type.Kind.ToString(),
                    ["Layer"] = type.Layer,
                    ["IsAbstract"] = type.IsAbstract,
                    ["LineCount"] = type.LineCount
                }
            });
        }
        else
        {
            var subChunks = SplitIntoChunks(typeText, _config.ChunkSize, _config.ChunkOverlap);

            for (int i = 0; i < subChunks.Count; i++)
            {
                chunks.Add(new CodeChunk
                {
                    ChunkId = $"{type.TypeId}:chunk{i}",
                    ComponentId = type.TypeId,
                    ComponentName = type.FullName,
                    ChunkType = ChunkType.TypeDefinition,
                    Content = subChunks[i],
                    Metadata = new Dictionary<string, object>
                    {
                        ["TypeKind"] = type.Kind.ToString(),
                        ["Layer"] = type.Layer,
                        ["ChunkIndex"] = i,
                        ["TotalChunks"] = subChunks.Count
                    }
                });
            }
        }

        var methods = analysisResult.Methods.Where(m => m.TypeId == type.TypeId).ToList();
        foreach (var method in methods)
        {
            var methodChunk = BuildMethodChunk(method, type);
            if (methodChunk != null)
            {
                chunks.Add(methodChunk);
            }
        }

        return chunks;
    }

    private string BuildTypeText(TypeInfo type, CodeAnalysisResult analysisResult)
    {
        var text = new System.Text.StringBuilder();

        text.AppendLine($"Type: {type.FullName}");
        text.AppendLine($"Kind: {type.Kind}");
        text.AppendLine($"Namespace: {type.Namespace}");
        text.AppendLine($"Layer: {type.Layer}");
        text.AppendLine($"Accessibility: {type.Accessibility}");

        if (type.IsAbstract)
            text.AppendLine("Abstract: true");

        if (type.IsSealed)
            text.AppendLine("Sealed: true");

        if (type.Interfaces.Any())
            text.AppendLine($"Implements: {string.Join(", ", type.Interfaces)}");

        if (type.BaseType != null)
            text.AppendLine($"Inherits: {type.BaseType}");

        var methods = analysisResult.Methods.Where(m => m.TypeId == type.TypeId).ToList();
        if (methods.Any())
        {
            text.AppendLine($"\nMethods ({methods.Count}):");
            foreach (var method in methods.Take(10))
            {
                text.AppendLine($"  - {method.Name}({string.Join(", ", method.Parameters.Select(p => p.Type))})");
            }
        }

        var properties = analysisResult.Properties.Where(p => p.TypeId == type.TypeId).ToList();
        if (properties.Any())
        {
            text.AppendLine($"\nProperties ({properties.Count}):");
            foreach (var prop in properties.Take(10))
            {
                text.AppendLine($"  - {prop.PropertyType} {prop.Name}");
            }
        }

        return text.ToString();
    }

    private CodeChunk? BuildMethodChunk(MethodInfo method, TypeInfo type)
    {
        if (method.LineCount < 5)
            return null;

        var text = new System.Text.StringBuilder();
        text.AppendLine($"Method: {type.FullName}.{method.Name}");
        text.AppendLine($"Return Type: {method.ReturnType}");
        text.AppendLine($"Parameters: {string.Join(", ", method.Parameters.Select(p => $"{p.Type} {p.Name}"))}");
        text.AppendLine($"Accessibility: {method.Accessibility}");

        if (method.IsAsync)
            text.AppendLine("Async: true");

        if (method.IsStatic)
            text.AppendLine("Static: true");

        text.AppendLine($"Complexity: {method.CyclomaticComplexity}");
        text.AppendLine($"Lines: {method.LineCount}");

        return new CodeChunk
        {
            ChunkId = method.MethodId,
            ComponentId = method.TypeId,
            ComponentName = $"{type.FullName}.{method.Name}",
            ChunkType = ChunkType.MethodDefinition,
            Content = text.ToString(),
            Metadata = new Dictionary<string, object>
            {
                ["IsAsync"] = method.IsAsync,
                ["Complexity"] = method.CyclomaticComplexity,
                ["ParameterCount"] = method.ParameterCount
            }
        };
    }

    private List<string> SplitIntoChunks(string text, int chunkSize, int overlap)
    {
        var chunks = new List<string>();

        if (text.Length <= chunkSize)
        {
            chunks.Add(text);
            return chunks;
        }

        int start = 0;
        while (start < text.Length)
        {
            int end = Math.Min(start + chunkSize, text.Length);

            var chunk = text.Substring(start, end - start);
            chunks.Add(chunk);

            if (end >= text.Length)
                break;

            start = end - overlap;
        }

        return chunks;
    }
}