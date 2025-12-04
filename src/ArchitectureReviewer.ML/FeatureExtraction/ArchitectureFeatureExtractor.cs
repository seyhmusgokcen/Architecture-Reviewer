using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.ML.FeatureExtraction;

/// <summary>
/// Extracts ML features from architectural components
/// </summary>
public sealed class ArchitectureFeatureExtractor
{
    private readonly ILogger<ArchitectureFeatureExtractor> _logger;

    public ArchitectureFeatureExtractor(ILogger<ArchitectureFeatureExtractor> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Extracts features for all types in the analysis
    /// </summary>
    public IReadOnlyList<ArchitectureFeatureSet> ExtractFeatures(CodeAnalysisResult analysisResult, DependencyGraph graph, GraphMetrics metrics)
    {
        _logger.LogInformation("Extracting ML features from architecture");

        var featureSets = new List<ArchitectureFeatureSet>();

        foreach (var type in analysisResult.Types.Where(t => t.Kind == TypeKind.Class))
        {
            var features = ExtractTypeFeatures(type, analysisResult, graph, metrics);

            featureSets.Add(new ArchitectureFeatureSet
            {
                ComponentId = type.TypeId,
                Features = features,
                Labels = new List<string>() // Labels would be added during training
            });
        }

        _logger.LogInformation("Extracted features for {Count} components", featureSets.Count);

        return featureSets;
    }

    /// <summary>
    /// Extracts 50+ features for a single type
    /// </summary>
    private Dictionary<string, double> ExtractTypeFeatures(TypeInfo type, CodeAnalysisResult analysisResult, DependencyGraph graph, GraphMetrics metrics)
    {
        var features = new Dictionary<string, double>();

        // Basic code metrics (10 features)
        ExtractCodeMetrics(features, type, analysisResult);

        // Structural features (12 features)
        ExtractStructuralFeatures(features, type, analysisResult);

        // Graph-based features (15 features)
        ExtractGraphFeatures(features, type.TypeId, graph, metrics);

        // Semantic features (8 features)
        ExtractSemanticFeatures(features, type.TypeId, analysisResult);

        // Layer and architecture features (5 features)
        ExtractArchitectureFeatures(features, type, graph);

        // Naming and convention features (5 features)
        ExtractNamingFeatures(features, type, analysisResult);

        return features;
    }

    private void ExtractCodeMetrics(Dictionary<string, double> features, TypeInfo type, CodeAnalysisResult analysisResult)
    {
        var methods = analysisResult.Methods.Where(m => m.TypeId == type.TypeId).ToList();
        var properties = analysisResult.Properties.Where(p => p.TypeId == type.TypeId).ToList();

        features["LineCount"] = type.LineCount;
        features["CyclomaticComplexity"] = type.CyclomaticComplexity;
        features["MethodCount"] = methods.Count;
        features["PropertyCount"] = properties.Count;
        features["PublicMethodCount"] = methods.Count(m => m.Accessibility == AccessModifier.Public);
        features["PrivateMethodCount"] = methods.Count(m => m.Accessibility == AccessModifier.Private);
        features["StaticMethodCount"] = methods.Count(m => m.IsStatic);
        features["AsyncMethodCount"] = methods.Count(m => m.IsAsync);
        features["AvgMethodComplexity"] = methods.Any() ? methods.Average(m => m.CyclomaticComplexity) : 0;
        features["MaxMethodComplexity"] = methods.Any() ? methods.Max(m => m.CyclomaticComplexity) : 0;
    }

    private void ExtractStructuralFeatures(Dictionary<string, double> features, TypeInfo type, CodeAnalysisResult analysisResult)
    {
        var methods = analysisResult.Methods.Where(m => m.TypeId == type.TypeId).ToList();

        features["IsAbstract"] = type.IsAbstract ? 1.0 : 0.0;
        features["IsSealed"] = type.IsSealed ? 1.0 : 0.0;
        features["IsStatic"] = type.IsStatic ? 1.0 : 0.0;
        features["IsGeneric"] = type.IsGeneric ? 1.0 : 0.0;
        features["InterfaceCount"] = type.Interfaces.Count;
        features["HasBaseClass"] = type.BaseType != null ? 1.0 : 0.0;
        features["AttributeCount"] = type.Attributes.Count;
        features["GenericParameterCount"] = type.GenericParameters.Count;

        var avgMethodLength = methods.Any() ? methods.Average(m => m.LineCount) : 0;
        var avgParameterCount = methods.Any() ? methods.Average(m => m.ParameterCount) : 0;

        features["AvgMethodLength"] = avgMethodLength;
        features["MaxMethodLength"] = methods.Any() ? methods.Max(m => m.LineCount) : 0;
        features["AvgParameterCount"] = avgParameterCount;
        features["MaxParameterCount"] = methods.Any() ? methods.Max(m => m.ParameterCount) : 0;
    }

    private void ExtractGraphFeatures(Dictionary<string, double> features, string typeId, DependencyGraph graph, GraphMetrics metrics)
    {
        var coupling = metrics.CouplingMetrics.GetValueOrDefault(typeId);

        if (coupling != null)
        {
            features["FanIn"] = coupling.FanIn;
            features["FanOut"] = coupling.FanOut;
            features["Instability"] = coupling.Instability;
            features["Abstractness"] = coupling.Abstractness;
            features["DistanceFromMainSequence"] = coupling.DistanceFromMainSequence;
        }
        else
        {
            features["FanIn"] = 0;
            features["FanOut"] = 0;
            features["Instability"] = 0;
            features["Abstractness"] = 0;
            features["DistanceFromMainSequence"] = 0;
        }

        features["PageRank"] = metrics.PageRankScores.GetValueOrDefault(typeId, 0.0);
        features["BetweennessCentrality"] = metrics.BetweennessCentrality.GetValueOrDefault(typeId, 0.0);
        features["ClosenessCentrality"] = metrics.ClosenessCentrality.GetValueOrDefault(typeId, 0.0);

        var isInCycle = metrics.Cycles.Any(c => c.Path.Contains(typeId));
        features["IsInCycle"] = isInCycle ? 1.0 : 0.0;

        var cycleCount = metrics.Cycles.Count(c => c.Path.Contains(typeId));
        features["CycleParticipationCount"] = cycleCount;

        var isInSCC = metrics.StronglyConnectedComponents.Any(scc => scc.NodeIds.Contains(typeId));
        features["IsInStronglyConnectedComponent"] = isInSCC ? 1.0 : 0.0;

        var communitySize = metrics.Communities.FirstOrDefault(c => c.NodeIds.Contains(typeId))?.NodeIds.Count ?? 0;
        features["CommunitySize"] = communitySize;

        features["IsHotspot"] = metrics.Hotspots.Any(h => h.NodeId == typeId) ? 1.0 : 0.0;
        features["HotspotRiskScore"] = metrics.Hotspots.FirstOrDefault(h => h.NodeId == typeId)?.RiskScore ?? 0.0;
    }

    private void ExtractSemanticFeatures(Dictionary<string, double> features, string typeId, CodeAnalysisResult analysisResult)
    {
        var semanticContext = analysisResult.SemanticContexts.GetValueOrDefault(typeId);

        if (semanticContext != null)
        {
            features["UsesReflection"] = semanticContext.UsesReflection ? 1.0 : 0.0;
            features["UsesDynamicDispatch"] = semanticContext.UsesDynamicDispatch ? 1.0 : 0.0;
            features["AsyncBoundaryCount"] = semanticContext.AsyncBoundaries.Count;
            features["IOOperationCount"] = semanticContext.IOOperations.Count;
        }
        else
        {
            features["UsesReflection"] = 0.0;
            features["UsesDynamicDispatch"] = 0.0;
            features["AsyncBoundaryCount"] = 0.0;
            features["IOOperationCount"] = 0.0;
        }

        var inheritanceRelations = analysisResult.InheritanceRelations
            .Where(r => r.DerivedTypeId == typeId || r.BaseTypeId == typeId)
            .ToList();

        features["InheritanceDepth"] = CalculateInheritanceDepth(typeId, analysisResult);
        features["DerivedClassCount"] = inheritanceRelations.Count(r => r.BaseTypeId == typeId);
        features["ImplementedInterfaceCount"] = inheritanceRelations.Count(r => r.DerivedTypeId == typeId && r.Kind == InheritanceKind.InterfaceImplementation);
        features["VirtualMethodCount"] = analysisResult.Methods.Count(m => m.TypeId == typeId && m.IsVirtual);
    }

    private void ExtractArchitectureFeatures(Dictionary<string, double> features, TypeInfo type, DependencyGraph graph)
    {
        var node = graph.NodeIndex.GetValueOrDefault(type.TypeId);

        var layerValue = node?.Layer switch
        {
            "Domain" => 1.0,
            "Application" => 2.0,
            "Infrastructure" => 3.0,
            "Presentation" => 4.0,
            _ => 0.0
        };

        features["Layer"] = layerValue;
        features["IsDomainLayer"] = node?.Layer == "Domain" ? 1.0 : 0.0;
        features["IsApplicationLayer"] = node?.Layer == "Application" ? 1.0 : 0.0;
        features["IsInfrastructureLayer"] = node?.Layer == "Infrastructure" ? 1.0 : 0.0;
        features["IsPresentationLayer"] = node?.Layer == "Presentation" ? 1.0 : 0.0;
    }

    private void ExtractNamingFeatures(Dictionary<string, double> features, TypeInfo type, CodeAnalysisResult analysisResult)
    {
        var name = type.FullName.Split('.').Last();
        var methods = analysisResult.Methods.Where(m => m.TypeId == type.TypeId).ToList();

        features["NameLength"] = name.Length;
        features["HasSuffix"] = HasCommonSuffix(name) ? 1.0 : 0.0;
        features["HasPrefix"] = HasCommonPrefix(name) ? 1.0 : 0.0;

        var verbDiversity = CalculateVerbDiversity(methods);
        features["MethodVerbDiversity"] = verbDiversity;

        var avgNameLength = methods.Any() ? methods.Average(m => m.Name.Length) : 0;
        features["AvgMethodNameLength"] = avgNameLength;
    }

    private int CalculateInheritanceDepth(string typeId, CodeAnalysisResult analysisResult)
    {
        var depth = 0;
        var currentTypeId = typeId;

        while (true)
        {
            var baseRelation = analysisResult.InheritanceRelations
                .FirstOrDefault(r => r.DerivedTypeId == currentTypeId &&
                                   r.Kind == InheritanceKind.ClassInheritance);

            if (baseRelation == null) break;

            depth++;
            currentTypeId = baseRelation.BaseTypeId;

            if (depth > 10) break; // Safety limit
        }

        return depth;
    }

    private bool HasCommonSuffix(string name)
    {
        var suffixes = new[] { "Service", "Repository", "Controller", "Manager", "Handler",
                              "Factory", "Builder", "Provider", "Helper", "Util" };
        return suffixes.Any(s => name.EndsWith(s, StringComparison.Ordinal));
    }

    private bool HasCommonPrefix(string name)
    {
        var prefixes = new[] { "Base", "Abstract", "I" };
        return prefixes.Any(p => name.StartsWith(p, StringComparison.Ordinal));
    }

    private double CalculateVerbDiversity(List<MethodInfo> methods)
    {
        if (!methods.Any()) return 0;

        var verbs = new[] { "Get", "Set", "Create", "Update", "Delete", "Add", "Remove",
                           "Save", "Load", "Process", "Calculate", "Validate", "Handle" };

        var foundVerbs = methods
            .Select(m => verbs.FirstOrDefault(v => m.Name.StartsWith(v, StringComparison.Ordinal)))
            .Where(v => v != null)
            .Distinct()
            .Count();

        return (double)foundVerbs / verbs.Length;
    }
}