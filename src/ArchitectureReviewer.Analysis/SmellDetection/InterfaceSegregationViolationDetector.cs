using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Detects Interface Segregation Principle violations
/// </summary>
public sealed class InterfaceSegregationViolationDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.InterfaceSegregationViolation;
    protected override string SmellTitle => "Interface Segregation Principle Violation";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.Medium;

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        var interfaces = context.AnalysisResult.Types
            .Where(t => t.Kind == TypeKind.Interface)
            .ToList();

        foreach (var interfaceType in interfaces)
        {
            var methods = context.AnalysisResult.Methods
                .Where(m => m.TypeId == interfaceType.TypeId)
                .ToList();

            var properties = context.AnalysisResult.Properties
                .Where(p => p.TypeId == interfaceType.TypeId)
                .ToList();

            var totalMembers = methods.Count + properties.Count;

            if (totalMembers > 10)
            {
                var implementers = context.AnalysisResult.InheritanceRelations
                    .Where(r => r.BaseTypeId == interfaceType.TypeId &&
                               r.Kind == InheritanceKind.InterfaceImplementation)
                    .Select(r => r.DerivedTypeId)
                    .ToList();

                var evidence = new List<string>
                {
                    $"Interface has {totalMembers} members ({methods.Count} methods, {properties.Count} properties)",
                    $"Implemented by {implementers.Count} types"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["MemberCount"] = totalMembers,
                    ["MethodCount"] = methods.Count,
                    ["PropertyCount"] = properties.Count,
                    ["ImplementerCount"] = implementers.Count
                };

                smells.Add(CreateSmell(
                    interfaceType.TypeId,
                    interfaceType.FullName,
                    "Interface is too large and should be split into smaller, more focused interfaces",
                    evidence,
                    metrics,
                    CreateLocation()));
            }
        }

        return smells;
    }
}