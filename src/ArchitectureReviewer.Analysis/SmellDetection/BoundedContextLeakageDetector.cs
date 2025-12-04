using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Detects bounded context leakage
/// </summary>
public sealed class BoundedContextLeakageDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.BoundedContextLeakage;
    protected override string SmellTitle => "Bounded Context Leakage";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.Critical;

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        var contextBoundaries = IdentifyContexts(context.AnalysisResult.Types);

        foreach (var sourceContext in contextBoundaries.Keys)
        {
            var sourceTypes = contextBoundaries[sourceContext];

            foreach (var sourceType in sourceTypes)
            {
                var dependencies = context.AnalysisResult.Dependencies
                    .Where(d => d.SourceTypeId == sourceType)
                    .ToList();

                var crossContextDeps = new List<string>();

                foreach (var dep in dependencies)
                {
                    var targetContext = FindContext(dep.TargetTypeId, contextBoundaries);

                    if (targetContext != null &&
                        targetContext != sourceContext &&
                        targetContext != "Shared")
                    {
                        crossContextDeps.Add($"{sourceContext} -> {targetContext}");
                    }
                }

                if (crossContextDeps.Count > 3)
                {
                    var evidence = new List<string>
                    {
                        $"Type in '{sourceContext}' context directly depends on {crossContextDeps.Count} types from other contexts",
                        $"Cross-context dependencies: {string.Join(", ", crossContextDeps.Distinct().Take(5))}"
                    };

                    var metrics = new Dictionary<string, object>
                    {
                        ["CrossContextDependencies"] = crossContextDeps.Count,
                        ["SourceContext"] = sourceContext
                    };

                    var type = context.AnalysisResult.Types.First(t => t.TypeId == sourceType);
                    smells.Add(CreateSmell(
                        sourceType,
                        type.FullName,
                        "Type violates bounded context boundaries by directly depending on other contexts",
                        evidence,
                        metrics,
                        CreateLocation()));
                }
            }
        }

        return smells;
    }

    private Dictionary<string, List<string>> IdentifyContexts(IReadOnlyList<TypeInfo> types)
    {
        var contexts = new Dictionary<string, List<string>>();

        foreach (var type in types)
        {
            var namespaceparts = type.Namespace.Split('.');
            var context = namespaceparts.Length > 2 ? namespaceparts[1] : "Unknown";

            if (!contexts.ContainsKey(context))
                contexts[context] = new List<string>();

            contexts[context].Add(type.TypeId);
        }

        return contexts;
    }

    private string? FindContext(string typeId, Dictionary<string, List<string>> contexts)
    {
        foreach (var kvp in contexts)
        {
            if (kvp.Value.Contains(typeId))
                return kvp.Key;
        }
        return null;
    }
}