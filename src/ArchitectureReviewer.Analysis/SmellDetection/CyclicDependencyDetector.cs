using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Detects cyclic dependencies
/// </summary>
public sealed class CyclicDependencyDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.CyclicDependency;
    protected override string SmellTitle => "Cyclic Dependency";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.High;

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        foreach (var cycle in context.Metrics.Cycles)
        {
            foreach (var nodeId in cycle.Path.Distinct())
            {
                var node = context.Graph.NodeIndex.GetValueOrDefault(nodeId);
                if (node == null) continue;

                var evidence = new List<string>
                {
                    $"Participates in dependency cycle of depth {cycle.Depth}",
                    $"Cycle path: {string.Join(" -> ", cycle.Path.Select(id => context.Graph.NodeIndex.GetValueOrDefault(id)?.Name ?? id).Take(5))}",
                    $"Cycle severity: {cycle.Severity:F1}"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["CycleDepth"] = cycle.Depth,
                    ["CycleSeverity"] = cycle.Severity,
                    ["CycleLength"] = cycle.Path.Count
                };

                smells.Add(CreateSmell(
                    nodeId,
                    node.Name,
                    "Type participates in a circular dependency that should be broken",
                    evidence,
                    metrics,
                    CreateLocation(),
                    cycle.Severity > 50 ? SeverityLevel.Critical : SeverityLevel.High));
            }
        }

        return smells.DistinctBy(s => s.AffectedComponentId).ToList();
    }
}