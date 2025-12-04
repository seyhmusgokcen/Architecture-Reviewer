using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Detects God Class anti-pattern
/// </summary>
public sealed class GodClassDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.GodClass;
    protected override string SmellTitle => "God Class";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.Critical;

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        foreach (var type in context.AnalysisResult.Types.Where(t => t.Kind == TypeKind.Class))
        {
            var methods = context.AnalysisResult.Methods.Where(m => m.TypeId == type.TypeId).ToList();
            var properties = context.AnalysisResult.Properties.Where(p => p.TypeId == type.TypeId).ToList();
            var dependencies = context.AnalysisResult.Dependencies.Where(d => d.SourceTypeId == type.TypeId).ToList();

            var godClassScore = CalculateGodClassScore(type, methods, properties, dependencies);

            if (godClassScore > 70)
            {
                var evidence = new List<string>
                {
                    $"Class has {methods.Count} methods and {properties.Count} properties",
                    $"Lines of code: {type.LineCount}",
                    $"Cyclomatic complexity: {type.CyclomaticComplexity}",
                    $"Depends on {dependencies.Count} other types",
                    $"God class score: {godClassScore}"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["MethodCount"] = methods.Count,
                    ["PropertyCount"] = properties.Count,
                    ["LineCount"] = type.LineCount,
                    ["Complexity"] = type.CyclomaticComplexity,
                    ["DependencyCount"] = dependencies.Count,
                    ["GodClassScore"] = godClassScore
                };

                smells.Add(CreateSmell(
                    type.TypeId,
                    type.FullName,
                    "Class has too many responsibilities and should be decomposed",
                    evidence,
                    metrics,
                    CreateLocation()));
            }
        }

        return smells;
    }

    private double CalculateGodClassScore(
        TypeInfo type,
        List<MethodInfo> methods,
        List<PropertyInfo> properties,
        List<DependencyRelation> dependencies)
    {
        var score = 0.0;

        if (methods.Count > 20) score += 20;
        if (properties.Count > 15) score += 15;
        if (type.LineCount > 500) score += 25;
        if (type.CyclomaticComplexity > 50) score += 20;
        if (dependencies.Count > 15) score += 20;

        return score;
    }
}