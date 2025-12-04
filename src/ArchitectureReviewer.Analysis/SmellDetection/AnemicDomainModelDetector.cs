using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Detects Anemic Domain Model anti-pattern
/// </summary>
public sealed class AnemicDomainModelDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.AnemicDomainModel;
    protected override string SmellTitle => "Anemic Domain Model";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.High;

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        var domainTypes = context.AnalysisResult.Types
            .Where(t => t.Layer == "Domain" && t.Kind == TypeKind.Class)
            .ToList();

        foreach (var type in domainTypes)
        {
            var properties = context.AnalysisResult.Properties
                .Where(p => p.TypeId == type.TypeId)
                .ToList();

            var methods = context.AnalysisResult.Methods
                .Where(m => m.TypeId == type.TypeId &&
                           !m.Name.StartsWith("get_") &&
                           !m.Name.StartsWith("set_"))
                .ToList();

            var behaviorMethods = methods.Where(m => m.CyclomaticComplexity > 1).ToList();

            var behaviorRatio = properties.Count > 0
                ? (double)behaviorMethods.Count / properties.Count
                : 0;

            if (properties.Count > 3 && behaviorRatio < 0.3)
            {
                var evidence = new List<string>
                {
                    $"Domain class has {properties.Count} properties but only {behaviorMethods.Count} behavior methods",
                    $"Behavior-to-property ratio: {behaviorRatio:P0}",
                    "Most properties have public setters indicating data-centric design"
                };

                var publicSetters = properties.Count(p => p.HasSetter);

                var metrics = new Dictionary<string, object>
                {
                    ["PropertyCount"] = properties.Count,
                    ["BehaviorMethodCount"] = behaviorMethods.Count,
                    ["BehaviorRatio"] = behaviorRatio,
                    ["PublicSetters"] = publicSetters
                };

                smells.Add(CreateSmell(
                    type.TypeId,
                    type.FullName,
                    "Domain model lacks business logic and behaves like a data container",
                    evidence,
                    metrics,
                    CreateLocation()));
            }
        }

        return smells;
    }
}