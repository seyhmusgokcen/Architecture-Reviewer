using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Detects async anti-patterns
/// </summary>
public sealed class AsyncAntiPatternDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.AsyncVoidMethod;
    protected override string SmellTitle => "Async Anti-Pattern";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.High;

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        foreach (var method in context.AnalysisResult.Methods.Where(m => m.IsAsync))
        {
            if (method.ReturnType == "void")
            {
                var evidence = new List<string>
                {
                    "Async method returns void instead of Task",
                    "Async void methods cannot be awaited and exceptions are hard to handle"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["ReturnType"] = method.ReturnType,
                    ["IsEventHandler"] = method.Name.Contains("_") || method.Name.EndsWith("Handler")
                };

                var type = context.AnalysisResult.Types.First(t => t.TypeId == method.TypeId);
                smells.Add(CreateSmell(
                    method.MethodId,
                    $"{type.FullName}.{method.Name}",
                    "Async void method should return Task (unless it's an event handler)",
                    evidence,
                    metrics,
                    CreateLocation()));
            }
        }

        foreach (var context2 in context.AnalysisResult.SemanticContexts.Values)
        {
            if (context2.AsyncBoundaries.Any(b => b.Contains("Task.Run")))
            {
                var asyncBoundaries = context2.AsyncBoundaries
                    .Where(b => b.Contains("Task.Run"))
                    .ToList();

                if (asyncBoundaries.Count > 2)
                {
                    var evidence = new List<string>
                    {
                        $"Component uses Task.Run {asyncBoundaries.Count} times",
                        "Excessive use of Task.Run may indicate async-over-sync pattern"
                    };

                    var metrics = new Dictionary<string, object>
                    {
                        ["TaskRunCount"] = asyncBoundaries.Count
                    };

                    smells.Add(CreateSmell(
                        context2.SymbolId,
                        context2.SymbolId,
                        "Potential async-over-sync blocking pattern",
                        evidence,
                        metrics,
                        CreateLocation(),
                        SeverityLevel.Medium));
                }
            }
        }

        return smells;
    }
}