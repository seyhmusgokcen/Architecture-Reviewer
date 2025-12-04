using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Detects Open/Closed Principle violations
/// </summary>
public sealed class OpenClosedViolationDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.OpenClosedViolation;
    protected override string SmellTitle => "Open/Closed Principle Violation";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.Medium;

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        foreach (var type in context.AnalysisResult.Types.Where(t =>
            t.Kind == TypeKind.Class && !t.IsAbstract))
        {
            var methods = context.AnalysisResult.Methods
                .Where(m => m.TypeId == type.TypeId && !m.IsVirtual && !m.IsOverride)
                .ToList();

            var switchStatementCount = 0;

            foreach (var method in methods)
            {
                if (method.Name.Contains("Switch") || method.CyclomaticComplexity > 10)
                    switchStatementCount++;
            }

            var dependencies = context.AnalysisResult.Dependencies
                .Where(d => d.SourceTypeId == type.TypeId)
                .ToList();

            var concreteTypeDependencies = dependencies.Count(d =>
                !IsAbstractionOrInterface(d.TargetTypeId, context));

            if ((switchStatementCount > 2 || concreteTypeDependencies > 8) &&
                !type.IsSealed &&
                type.Interfaces.Count == 0)
            {
                var evidence = new List<string>
                {
                    $"Class is not sealed and has {concreteTypeDependencies} concrete dependencies",
                    $"Found {switchStatementCount} methods with high complexity (potential switch statements)",
                    "Class is not open for extension (no virtual methods or interfaces)"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["ConcreteDependencies"] = concreteTypeDependencies,
                    ["HighComplexityMethods"] = switchStatementCount,
                    ["InterfaceCount"] = type.Interfaces.Count
                };

                smells.Add(CreateSmell(
                    type.TypeId,
                    type.FullName,
                    "Class depends on concrete types and uses conditional logic instead of polymorphism",
                    evidence,
                    metrics,
                    CreateLocation()));
            }
        }

        return smells;
    }

    private bool IsAbstractionOrInterface(string typeId, SmellDetectionContext context)
    {
        var type = context.AnalysisResult.Types.FirstOrDefault(t => t.TypeId == typeId);
        return type != null && (type.Kind == TypeKind.Interface || type.IsAbstract);
    }
}