using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Detects Dependency Inversion Principle violations
/// </summary>
public sealed class DependencyInversionViolationDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.DependencyInversionViolation;
    protected override string SmellTitle => "Dependency Inversion Principle Violation";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.High;

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        var highLevelTypes = context.AnalysisResult.Types
            .Where(t => t.Layer == "Application" || t.Layer == "Domain")
            .ToList();

        foreach (var type in highLevelTypes)
        {
            var dependencies = context.AnalysisResult.Dependencies
                .Where(d => d.SourceTypeId == type.TypeId)
                .ToList();

            var concreteLowLevelDeps = new List<string>();

            foreach (var dep in dependencies)
            {
                var targetType = context.AnalysisResult.Types.FirstOrDefault(t => t.TypeId == dep.TargetTypeId);

                if (targetType != null &&
                    targetType.Kind == TypeKind.Class &&
                    !targetType.IsAbstract &&
                    (targetType.Layer == "Infrastructure" || targetType.Namespace.Contains("Data")))
                {
                    concreteLowLevelDeps.Add(targetType.FullName);
                }
            }

            if (concreteLowLevelDeps.Count > 2)
            {
                var evidence = new List<string>
                {
                    $"High-level module depends on {concreteLowLevelDeps.Count} concrete low-level types",
                    $"Concrete dependencies: {string.Join(", ", concreteLowLevelDeps.Take(5))}"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["ConcreteDependencyCount"] = concreteLowLevelDeps.Count,
                    ["Layer"] = type.Layer
                };

                smells.Add(CreateSmell(
                    type.TypeId,
                    type.FullName,
                    "High-level module depends on concrete low-level implementations instead of abstractions",
                    evidence,
                    metrics,
                    CreateLocation()));
            }
        }

        return smells;
    }
}