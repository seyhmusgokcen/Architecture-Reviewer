using System.Collections.Concurrent;
using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.Graph;

/// <summary>
/// Builds weighted dependency graphs from code analysis results
/// </summary>
public sealed class DependencyGraphBuilder : IDependencyGraphBuilder
{
    private readonly ILogger<DependencyGraphBuilder> _logger;

    public DependencyGraphBuilder(ILogger<DependencyGraphBuilder> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public DependencyGraph BuildGraph(CodeAnalysisResult analysisResult)
    {
        if (analysisResult == null)
        {
            throw new ArgumentNullException(nameof(analysisResult));
        }

        _logger.LogInformation("Building dependency graph from analysis results");

        var nodes = new ConcurrentBag<GraphNode>();
        var edges = new ConcurrentBag<GraphEdge>();

        BuildTypeNodes(analysisResult.Types, nodes);
        BuildMethodNodes(analysisResult.Methods, nodes);
        BuildPropertyNodes(analysisResult.Properties, nodes);

        BuildInheritanceEdges(analysisResult.InheritanceRelations, edges);
        BuildDependencyEdges(analysisResult.Dependencies, edges);
        BuildInvocationEdges(analysisResult.Invocations, edges);

        var nodeList = nodes.ToList();
        var edgeList = edges.ToList();

        var nodeIndex = nodeList.ToDictionary(n => n.Id, n => n);

        NormalizeEdgeWeights(edgeList);

        _logger.LogInformation(
            "Graph built: {NodeCount} nodes, {EdgeCount} edges",
            nodeList.Count, edgeList.Count);

        return new DependencyGraph
        {
            Nodes = nodeList,
            Edges = edgeList,
            NodeIndex = nodeIndex
        };
    }

    private void BuildTypeNodes(
        IReadOnlyList<TypeInfo> types,
        ConcurrentBag<GraphNode> nodes)
    {
        foreach (var type in types)
        {
            var layer = InferLayer(type.Namespace);

            var metadata = new Dictionary<string, object>
            {
                ["FullName"] = type.FullName,
                ["Namespace"] = type.Namespace,
                ["ProjectId"] = type.ProjectId,
                ["Kind"] = type.Kind.ToString(),
                ["IsAbstract"] = type.IsAbstract,
                ["IsSealed"] = type.IsSealed,
                ["IsStatic"] = type.IsStatic,
                ["IsGeneric"] = type.IsGeneric,
                ["InterfaceCount"] = type.Interfaces.Count,
                ["LineCount"] = type.LineCount,
                ["Complexity"] = type.CyclomaticComplexity
            };

            nodes.Add(new GraphNode
            {
                Id = type.TypeId,
                Name = type.FullName.Split('.').Last(),
                Kind = NodeKind.Type,
                Layer = layer,
                Metadata = metadata
            });
        }
    }

    private void BuildMethodNodes(
        IReadOnlyList<MethodInfo> methods,
        ConcurrentBag<GraphNode> nodes)
    {
        foreach (var method in methods)
        {
            var metadata = new Dictionary<string, object>
            {
                ["TypeId"] = method.TypeId,
                ["IsAsync"] = method.IsAsync,
                ["IsStatic"] = method.IsStatic,
                ["IsVirtual"] = method.IsVirtual,
                ["ParameterCount"] = method.ParameterCount,
                ["ReturnType"] = method.ReturnType,
                ["LineCount"] = method.LineCount,
                ["Complexity"] = method.CyclomaticComplexity
            };

            nodes.Add(new GraphNode
            {
                Id = method.MethodId,
                Name = method.Name,
                Kind = NodeKind.Method,
                Layer = "Implementation",
                Metadata = metadata
            });
        }
    }

    private void BuildPropertyNodes(
        IReadOnlyList<PropertyInfo> properties,
        ConcurrentBag<GraphNode> nodes)
    {
        foreach (var property in properties)
        {
            var metadata = new Dictionary<string, object>
            {
                ["TypeId"] = property.TypeId,
                ["PropertyType"] = property.PropertyType,
                ["HasGetter"] = property.HasGetter,
                ["HasSetter"] = property.HasSetter,
                ["IsAutoProperty"] = property.IsAutoProperty
            };

            nodes.Add(new GraphNode
            {
                Id = property.PropertyId,
                Name = property.Name,
                Kind = NodeKind.Property,
                Layer = "Implementation",
                Metadata = metadata
            });
        }
    }

    private void BuildInheritanceEdges(
        IReadOnlyList<InheritanceRelation> relations,
        ConcurrentBag<GraphEdge> edges)
    {
        foreach (var relation in relations)
        {
            var edgeKind = relation.Kind == InheritanceKind.ClassInheritance
                ? EdgeKind.Inheritance
                : EdgeKind.Implementation;

            var metadata = new Dictionary<string, object>
            {
                ["InheritanceKind"] = relation.Kind.ToString()
            };

            edges.Add(new GraphEdge
            {
                SourceId = relation.DerivedTypeId,
                TargetId = relation.BaseTypeId,
                Kind = edgeKind,
                Weight = 2.0,
                Metadata = metadata
            });
        }
    }

    private void BuildDependencyEdges(
        IReadOnlyList<DependencyRelation> dependencies,
        ConcurrentBag<GraphEdge> edges)
    {
        var groupedDeps = dependencies
            .GroupBy(d => (d.SourceTypeId, d.TargetTypeId))
            .ToList();

        foreach (var group in groupedDeps)
        {
            var weight = group.Sum(d => d.Weight);
            var kinds = group.Select(d => d.Kind.ToString()).Distinct().ToList();

            var metadata = new Dictionary<string, object>
            {
                ["DependencyKinds"] = string.Join(", ", kinds),
                ["Count"] = group.Count()
            };

            edges.Add(new GraphEdge
            {
                SourceId = group.Key.SourceTypeId,
                TargetId = group.Key.TargetTypeId,
                Kind = EdgeKind.Dependency,
                Weight = weight,
                Metadata = metadata
            });
        }
    }

    private void BuildInvocationEdges(
        IReadOnlyList<InvocationInfo> invocations,
        ConcurrentBag<GraphEdge> edges)
    {
        var groupedInvocations = invocations
            .GroupBy(i => (i.CallerMethodId, i.CalleeMethodId))
            .ToList();

        foreach (var group in groupedInvocations)
        {
            var metadata = new Dictionary<string, object>
            {
                ["InvocationCount"] = group.Count(),
                ["HasAsync"] = group.Any(i => i.IsAsync),
                ["HasExtensionMethod"] = group.Any(i => i.IsExtensionMethod)
            };

            edges.Add(new GraphEdge
            {
                SourceId = group.Key.CallerMethodId,
                TargetId = group.Key.CalleeMethodId,
                Kind = EdgeKind.Invocation,
                Weight = group.Count(),
                Metadata = metadata
            });
        }
    }

    private void NormalizeEdgeWeights(IReadOnlyList<GraphEdge> edges)
    {
        if (edges.Count == 0) return;

        var maxWeight = edges.Max(e => e.Weight);
        if (maxWeight <= 1.0) return;

        foreach (var edge in edges)
        {
            var normalized = edge.Weight / maxWeight;
            ((Dictionary<string, object>)edge.Metadata)["NormalizedWeight"] = normalized;
        }
    }

    private static string InferLayer(string namespaceName)
    {
        var lower = namespaceName.ToLowerInvariant();

        if (lower.Contains("domain")) return "Domain";
        if (lower.Contains("application") || lower.Contains("service")) return "Application";
        if (lower.Contains("infrastructure") || lower.Contains("data") || lower.Contains("persistence"))
            return "Infrastructure";
        if (lower.Contains("presentation") || lower.Contains("api") || lower.Contains("web") ||
            lower.Contains("ui") || lower.Contains("controllers"))
            return "Presentation";

        return "Unknown";
    }
}