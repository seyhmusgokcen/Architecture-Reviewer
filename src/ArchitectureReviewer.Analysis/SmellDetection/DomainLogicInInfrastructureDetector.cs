using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Detects domain logic in infrastructure layer
/// </summary>
public sealed class DomainLogicInInfrastructureDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.DomainLogicInInfrastructure;
    protected override string SmellTitle => "Domain Logic in Infrastructure Layer";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.High;

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        var infrastructureTypes = context.AnalysisResult.Types
            .Where(t => t.Layer == "Infrastructure" && t.Kind == TypeKind.Class)
            .ToList();

        foreach (var type in infrastructureTypes)
        {
            var methods = context.AnalysisResult.Methods
                .Where(m => m.TypeId == type.TypeId)
                .ToList();

            var businessLogicIndicators = 0;
            var suspiciousMethods = new List<string>();

            foreach (var method in methods)
            {
                if (method.CyclomaticComplexity > 5 &&
                    (method.Name.Contains("Calculate") ||
                     method.Name.Contains("Validate") ||
                     method.Name.Contains("Process") ||
                     method.Name.Contains("Apply")))
                {
                    businessLogicIndicators++;
                    suspiciousMethods.Add(method.Name);
                }
            }

            if (businessLogicIndicators > 2)
            {
                var evidence = new List<string>
                {
                    $"Infrastructure class contains {businessLogicIndicators} methods with business logic indicators",
                    $"Suspicious methods: {string.Join(", ", suspiciousMethods)}"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["BusinessLogicMethodCount"] = businessLogicIndicators,
                    ["AverageComplexity"] = methods.Average(m => m.CyclomaticComplexity)
                };

                smells.Add(CreateSmell(
                    type.TypeId,
                    type.FullName,
                    "Infrastructure layer contains business logic that should be in domain layer",
                    evidence,
                    metrics,
                    CreateLocation()));
            }
        }

        return smells;
    }
}