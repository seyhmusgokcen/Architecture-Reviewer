using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Detects layer violations
/// </summary>
public sealed class LayerViolationDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.LayerInversion;
    protected override string SmellTitle => "Layer Dependency Violation";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.Critical;

    private static readonly Dictionary<string, int> LayerHierarchy = new()
    {
        ["Presentation"] = 4,
        ["Application"] = 3,
        ["Domain"] = 2,
        ["Infrastructure"] = 1,
        ["Unknown"] = 0
    };

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        foreach (var edge in context.Graph.Edges.Where(e => e.Kind == EdgeKind.Dependency))
        {
            var sourceNode = context.Graph.NodeIndex.GetValueOrDefault(edge.SourceId);
            var targetNode = context.Graph.NodeIndex.GetValueOrDefault(edge.TargetId);

            if (sourceNode == null || targetNode == null) continue;

            var sourceLevel = LayerHierarchy.GetValueOrDefault(sourceNode.Layer, 0);
            var targetLevel = LayerHierarchy.GetValueOrDefault(targetNode.Layer, 0);

            if (sourceLevel < targetLevel && sourceLevel > 0 && targetLevel > 0)
            {
                var evidence = new List<string>
                {
                    $"Lower layer '{sourceNode.Layer}' depends on higher layer '{targetNode.Layer}'",
                    $"Source: {sourceNode.Name}",
                    $"Target: {targetNode.Name}"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["SourceLayer"] = sourceNode.Layer,
                    ["TargetLayer"] = targetNode.Layer,
                    ["LayerDistance"] = targetLevel - sourceLevel
                };

                smells.Add(CreateSmell(
                    sourceNode.Id,
                    sourceNode.Name,
                    $"Dependency violates layer architecture: {sourceNode.Layer} should not depend on {targetNode.Layer}",
                    evidence,
                    metrics,
                    CreateLocation()));
            }

            if (sourceNode.Layer == "Domain" && targetNode.Layer != "Domain")
            {
                var evidence = new List<string>
                {
                    $"Domain layer depends on {targetNode.Layer} layer",
                    $"Domain should be independent of infrastructure concerns"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["TargetLayer"] = targetNode.Layer
                };

                smells.Add(CreateSmell(
                    sourceNode.Id,
                    sourceNode.Name,
                    "Domain layer must not depend on other layers (Clean Architecture violation)",
                    evidence,
                    metrics,
                    CreateLocation(),
                    SeverityLevel.Critical));
            }
        }

        return smells.DistinctBy(s => s.AffectedComponentId).ToList();
    }
}