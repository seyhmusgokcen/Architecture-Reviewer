using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Detects constructor over-injection
/// </summary>
public sealed class ConstructorOverInjectionDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.ConstructorOverInjection;
    protected override string SmellTitle => "Constructor Over-Injection";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.Medium;

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        var constructors = context.AnalysisResult.Methods
            .Where(m => m.Name == ".ctor")
            .ToList();

        foreach (var constructor in constructors)
        {
            if (constructor.ParameterCount > 7)
            {
                var evidence = new List<string>
                {
                    $"Constructor has {constructor.ParameterCount} parameters",
                    "High parameter count suggests class has too many dependencies",
                    "Consider refactoring to reduce responsibilities"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["ParameterCount"] = constructor.ParameterCount
                };

                var type = context.AnalysisResult.Types.First(t => t.TypeId == constructor.TypeId);
                smells.Add(CreateSmell(
                    constructor.TypeId,
                    type.FullName,
                    "Constructor has too many dependencies indicating Single Responsibility violation",
                    evidence,
                    metrics,
                    CreateLocation()));
            }
        }

        return smells;
    }
}