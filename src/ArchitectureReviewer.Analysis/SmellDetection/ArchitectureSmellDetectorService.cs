using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Main service for detecting architecture smells
/// </summary>
public sealed class ArchitectureSmellDetectorService : IArchitectureSmellDetector
{
    private readonly ILogger<ArchitectureSmellDetectorService> _logger;

    public ArchitectureSmellDetectorService(ILogger<ArchitectureSmellDetectorService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task<IReadOnlyList<ArchitectureSmell>> DetectSmellsAsync(CodeAnalysisResult analysisResult, DependencyGraph graph, GraphMetrics metrics, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting architecture smell detection");

        var context = new SmellDetectionContext
        {
            AnalysisResult = analysisResult,
            Graph = graph,
            Metrics = metrics
        };

        var allSmells = new List<ArchitectureSmell>();

        _logger.LogDebug("Detecting SOLID violations");
        allSmells.AddRange(new SingleResponsibilityViolationDetector().Detect(context));
        allSmells.AddRange(new OpenClosedViolationDetector().Detect(context));
        allSmells.AddRange(new LiskovSubstitutionViolationDetector().Detect(context));
        allSmells.AddRange(new InterfaceSegregationViolationDetector().Detect(context));
        allSmells.AddRange(new DependencyInversionViolationDetector().Detect(context));

        _logger.LogDebug("Detecting DDD violations");
        allSmells.AddRange(new AnemicDomainModelDetector().Detect(context));
        allSmells.AddRange(new BoundedContextLeakageDetector().Detect(context));
        allSmells.AddRange(new LayerViolationDetector().Detect(context));
        allSmells.AddRange(new DomainLogicInInfrastructureDetector().Detect(context));

        _logger.LogDebug("Detecting design smells");
        allSmells.AddRange(new GodClassDetector().Detect(context));
        allSmells.AddRange(new CyclicDependencyDetector().Detect(context));
        allSmells.AddRange(new TightCouplingDetector().Detect(context));
        allSmells.AddRange(new AsyncAntiPatternDetector().Detect(context));
        allSmells.AddRange(new ConstructorOverInjectionDetector().Detect(context));
        allSmells.AddRange(new PrimitiveObsessionDetector().Detect(context));

        allSmells.AddRange(DetectHubLikeDependencies(context));
        allSmells.AddRange(DetectLowCohesion(context));
        allSmells.AddRange(DetectReflectionHotPath(context));
        allSmells.AddRange(DetectHardcodedSecrets(context));

        _logger.LogInformation("Detected {Count} architecture smells", allSmells.Count);

        return Task.FromResult<IReadOnlyList<ArchitectureSmell>>(allSmells
            .OrderByDescending(s => s.Severity)
            .ThenBy(s => s.Type)
            .ToList());
    }

    private List<ArchitectureSmell> DetectHubLikeDependencies(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        foreach (var coupling in context.Metrics.CouplingMetrics.Values)
        {
            if (coupling.FanIn > 20 || coupling.FanOut > 20)
            {
                var node = context.Graph.NodeIndex.GetValueOrDefault(coupling.NodeId);
                if (node == null) continue;

                var evidence = new List<string>
                {
                    $"Type acts as a hub: Fan-in={coupling.FanIn}, Fan-out={coupling.FanOut}",
                    "Hub-like dependencies indicate potential architectural bottleneck"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["FanIn"] = coupling.FanIn,
                    ["FanOut"] = coupling.FanOut
                };

                smells.Add(new ArchitectureSmell
                {
                    SmellId = Guid.NewGuid().ToString(),
                    Type = SmellType.HubLikeDependency,
                    Title = "Hub-Like Dependency",
                    Description = "Type has excessive incoming or outgoing dependencies",
                    Severity = SeverityLevel.High,
                    AffectedComponentId = coupling.NodeId,
                    AffectedComponentName = node.Name,
                    Evidence = evidence,
                    Metrics = metrics,
                    Location = new Location
                    {
                        FilePath = "",
                        StartLine = 0,
                        EndLine = 0,
                        StartColumn = 0,
                        EndColumn = 0
                    }
                });
            }
        }

        return smells;
    }

    private List<ArchitectureSmell> DetectLowCohesion(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        foreach (var type in context.AnalysisResult.Types.Where(t => t.Kind == TypeKind.Class))
        {
            var methods = context.AnalysisResult.Methods.Where(m => m.TypeId == type.TypeId).ToList();

            if (methods.Count < 3) continue;

            var responsibilities = methods
                .Select(m => m.Name.Split(new[] { "Get", "Set", "Create", "Update", "Delete" },
                    StringSplitOptions.RemoveEmptyEntries).FirstOrDefault())
                .Where(r => !string.IsNullOrEmpty(r))
                .Distinct()
                .ToList();

            var cohesionScore = responsibilities.Count > 0 ? 1.0 / responsibilities.Count : 1.0;

            if (cohesionScore < 0.3 && methods.Count > 5)
            {
                var evidence = new List<string>
                {
                    $"Class has {methods.Count} methods with low cohesion (score: {cohesionScore:F2})",
                    $"Methods seem to address {responsibilities.Count} different concerns"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["CohesionScore"] = cohesionScore,
                    ["MethodCount"] = methods.Count,
                    ["ResponsibilityCount"] = responsibilities.Count
                };

                smells.Add(new ArchitectureSmell
                {
                    SmellId = Guid.NewGuid().ToString(),
                    Type = SmellType.LowCohesion,
                    Title = "Low Cohesion",
                    Description = "Class methods are not strongly related",
                    Severity = SeverityLevel.Medium,
                    AffectedComponentId = type.TypeId,
                    AffectedComponentName = type.FullName,
                    Evidence = evidence,
                    Metrics = metrics,
                    Location = new Location
                    {
                        FilePath = "",
                        StartLine = 0,
                        EndLine = 0,
                        StartColumn = 0,
                        EndColumn = 0
                    }
                });
            }
        }

        return smells;
    }

    private List<ArchitectureSmell> DetectReflectionHotPath(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        foreach (var semanticContext in context.AnalysisResult.SemanticContexts.Values)
        {
            if (semanticContext.UsesReflection)
            {
                var evidence = new List<string>
                {
                    "Component uses reflection which may impact performance",
                    "Consider using source generators or compile-time alternatives"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["UsesReflection"] = true
                };

                smells.Add(new ArchitectureSmell
                {
                    SmellId = Guid.NewGuid().ToString(),
                    Type = SmellType.ReflectionHotPath,
                    Title = "Reflection in Hot Path",
                    Description = "Reflection usage detected which may cause performance issues",
                    Severity = SeverityLevel.Low,
                    AffectedComponentId = semanticContext.SymbolId,
                    AffectedComponentName = semanticContext.SymbolId,
                    Evidence = evidence,
                    Metrics = metrics,
                    Location = new Location
                    {
                        FilePath = "",
                        StartLine = 0,
                        EndLine = 0,
                        StartColumn = 0,
                        EndColumn = 0
                    }
                });
            }
        }

        return smells;
    }

    private List<ArchitectureSmell> DetectHardcodedSecrets(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        foreach (var type in context.AnalysisResult.Types)
        {
            var suspiciousFields = type.FullName.ToLowerInvariant();

            if (suspiciousFields.Contains("password") ||
                suspiciousFields.Contains("apikey") ||
                suspiciousFields.Contains("secret") ||
                suspiciousFields.Contains("connectionstring"))
            {
                var evidence = new List<string>
                {
                    "Type name suggests it may contain hardcoded secrets",
                    "Secrets should be stored in secure configuration"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["TypeName"] = type.FullName
                };

                smells.Add(new ArchitectureSmell
                {
                    SmellId = Guid.NewGuid().ToString(),
                    Type = SmellType.HardcodedSecrets,
                    Title = "Potential Hardcoded Secret",
                    Description = "Type may contain hardcoded secrets or credentials",
                    Severity = SeverityLevel.Critical,
                    AffectedComponentId = type.TypeId,
                    AffectedComponentName = type.FullName,
                    Evidence = evidence,
                    Metrics = metrics,
                    Location = new Location
                    {
                        FilePath = "",
                        StartLine = 0,
                        EndLine = 0,
                        StartColumn = 0,
                        EndColumn = 0
                    }
                });
            }
        }

        return smells;
    }
}