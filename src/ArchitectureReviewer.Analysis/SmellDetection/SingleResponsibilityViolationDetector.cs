using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Detects Single Responsibility Principle violations
/// </summary>
public sealed class SingleResponsibilityViolationDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.SingleResponsibilityViolation;
    protected override string SmellTitle => "Single Responsibility Principle Violation";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.High;

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        foreach (var type in context.AnalysisResult.Types.Where(t => t.Kind == TypeKind.Class))
        {
            var methods = context.AnalysisResult.Methods
                .Where(m => m.TypeId == type.TypeId)
                .ToList();

            var properties = context.AnalysisResult.Properties
                .Where(p => p.TypeId == type.TypeId)
                .ToList();

            var responsibilities = IdentifyResponsibilities(type, methods, properties);

            if (responsibilities.Count > 3)
            {
                var evidence = new List<string>
                {
                    $"Type has {methods.Count} methods across {responsibilities.Count} responsibilities",
                    $"Identified responsibilities: {string.Join(", ", responsibilities)}"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["MethodCount"] = methods.Count,
                    ["PropertyCount"] = properties.Count,
                    ["ResponsibilityCount"] = responsibilities.Count,
                    ["Complexity"] = type.CyclomaticComplexity
                };

                smells.Add(CreateSmell(
                    type.TypeId,
                    type.FullName,
                    $"Class appears to have {responsibilities.Count} distinct responsibilities, violating SRP",
                    evidence,
                    metrics,
                    CreateLocation()));
            }
        }

        return smells;
    }

    private List<string> IdentifyResponsibilities(
        TypeInfo type,
        List<MethodInfo> methods,
        List<PropertyInfo> properties)
    {
        var responsibilities = new HashSet<string>();

        var methodGroups = methods
            .Select(m => m.Name)
            .Select(name => ExtractVerb(name))
            .Where(verb => !string.IsNullOrEmpty(verb))
            .GroupBy(verb => verb)
            .Where(g => g.Count() >= 2);

        foreach (var group in methodGroups)
        {
            responsibilities.Add(group.Key);
        }

        if (methods.Any(m => m.Name.Contains("Save") || m.Name.Contains("Update") || m.Name.Contains("Delete")))
            responsibilities.Add("DataPersistence");

        if (methods.Any(m => m.Name.Contains("Validate") || m.Name.Contains("Check")))
            responsibilities.Add("Validation");

        if (methods.Any(m => m.Name.Contains("Send") || m.Name.Contains("Notify") || m.Name.Contains("Email")))
            responsibilities.Add("Communication");

        if (methods.Any(m => m.Name.Contains("Calculate") || m.Name.Contains("Compute")))
            responsibilities.Add("Calculation");

        if (methods.Any(m => m.Name.Contains("Log") || m.Name.Contains("Trace")))
            responsibilities.Add("Logging");

        if (responsibilities.Count == 0)
            responsibilities.Add("Unknown");

        return responsibilities.ToList();
    }

    private string ExtractVerb(string methodName)
    {
        var verbs = new[] { "Get", "Set", "Create", "Update", "Delete", "Save", "Load",
                           "Process", "Calculate", "Validate", "Send", "Receive", "Handle" };

        foreach (var verb in verbs)
        {
            if (methodName.StartsWith(verb, StringComparison.Ordinal))
                return verb;
        }

        return string.Empty;
    }
}