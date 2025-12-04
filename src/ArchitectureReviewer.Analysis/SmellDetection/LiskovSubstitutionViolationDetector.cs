using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Detects Liskov Substitution Principle violations
/// </summary>
public sealed class LiskovSubstitutionViolationDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.LiskovSubstitutionViolation;
    protected override string SmellTitle => "Liskov Substitution Principle Violation";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.High;

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        var inheritanceRelations = context.AnalysisResult.InheritanceRelations
            .Where(r => r.Kind == InheritanceKind.ClassInheritance)
            .ToList();

        foreach (var relation in inheritanceRelations)
        {
            var derived = context.AnalysisResult.Types.FirstOrDefault(t => t.TypeId == relation.DerivedTypeId);
            var baseType = context.AnalysisResult.Types.FirstOrDefault(t => t.TypeId == relation.BaseTypeId);

            if (derived == null || baseType == null) continue;

            var derivedMethods = context.AnalysisResult.Methods
                .Where(m => m.TypeId == derived.TypeId)
                .ToList();

            var throwingOverrides = derivedMethods
                .Where(m => m.IsOverride && MethodThrowsNotImplemented(m))
                .ToList();

            var weakenedPreconditions = CheckForWeakenedPreconditions(derived, baseType, context);
            var strengthenedPostconditions = CheckForStrengthenedPostconditions(derived, baseType, context);

            if (throwingOverrides.Count > 0 || weakenedPreconditions || strengthenedPostconditions)
            {
                var evidence = new List<string>();

                if (throwingOverrides.Count > 0)
                    evidence.Add($"{throwingOverrides.Count} overridden methods throw NotImplementedException");

                if (weakenedPreconditions)
                    evidence.Add("Derived class appears to weaken preconditions");

                if (strengthenedPostconditions)
                    evidence.Add("Derived class appears to strengthen postconditions");

                var metrics = new Dictionary<string, object>
                {
                    ["ThrowingOverrides"] = throwingOverrides.Count,
                    ["BaseTypeName"] = baseType.FullName
                };

                smells.Add(CreateSmell(
                    derived.TypeId,
                    derived.FullName,
                    $"Derived class violates LSP when substituting for {baseType.FullName}",
                    evidence,
                    metrics,
                    CreateLocation()));
            }
        }

        return smells;
    }

    private bool MethodThrowsNotImplemented(MethodInfo method)
    {
        return method.Name.Contains("NotImplemented") || method.CyclomaticComplexity == 1;
    }

    private bool CheckForWeakenedPreconditions(TypeInfo derived, TypeInfo baseType, SmellDetectionContext context)
    {
        var derivedMethods = context.AnalysisResult.Methods.Where(m => m.TypeId == derived.TypeId && m.IsOverride);
        return derivedMethods.Any(m => m.ParameterCount == 0 && m.Name.Contains("Validate"));
    }

    private bool CheckForStrengthenedPostconditions(TypeInfo derived, TypeInfo baseType, SmellDetectionContext context)
    {
        return false;
    }
}