using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Detects primitive obsession
/// </summary>
public sealed class PrimitiveObsessionDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.PrimitiveObsession;
    protected override string SmellTitle => "Primitive Obsession";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.Low;

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        foreach (var type in context.AnalysisResult.Types
            .Where(t => t.Layer == "Domain" && t.Kind == TypeKind.Class))
        {
            var properties = context.AnalysisResult.Properties
                .Where(p => p.TypeId == type.TypeId)
                .ToList();

            var primitiveProperties = properties
                .Where(p => IsPrimitiveType(p.PropertyType))
                .ToList();

            var domainConcepts = primitiveProperties
                .Where(p => p.Name.Contains("Id") ||
                           p.Name.Contains("Email") ||
                           p.Name.Contains("Phone") ||
                           p.Name.Contains("Address") ||
                           p.Name.Contains("Url"))
                .ToList();

            if (domainConcepts.Count >= 3)
            {
                var evidence = new List<string>
                {
                    $"Domain class has {domainConcepts.Count} domain concepts represented as primitives",
                    $"Consider creating value objects for: {string.Join(", ", domainConcepts.Select(p => p.Name))}"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["PrimitivePropertyCount"] = primitiveProperties.Count,
                    ["DomainConceptCount"] = domainConcepts.Count
                };

                smells.Add(CreateSmell(
                    type.TypeId,
                    type.FullName,
                    "Domain concepts are represented as primitives instead of value objects",
                    evidence,
                    metrics,
                    CreateLocation()));
            }
        }

        return smells;
    }

    private bool IsPrimitiveType(string typeName)
    {
        var primitives = new[] { "string", "int", "long", "decimal", "double", "bool", "DateTime", "Guid" };
        return primitives.Any(p => typeName.Contains(p));
    }
}