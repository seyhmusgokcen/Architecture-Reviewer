using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Detects tight coupling
/// </summary>
public sealed class TightCouplingDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.TightCoupling;
    protected override string SmellTitle => "Tight Coupling";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.Medium;

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        var smells = new List<ArchitectureSmell>();

        foreach (var coupling in context.Metrics.CouplingMetrics.Values)
        {
            var totalCoupling = coupling.FanIn + coupling.FanOut;

            if (totalCoupling > 15 || coupling.Instability > 0.8)
            {
                var node = context.Graph.NodeIndex.GetValueOrDefault(coupling.NodeId);
                if (node == null) continue;

                var evidence = new List<string>
                {
                    $"Fan-in: {coupling.FanIn}, Fan-out: {coupling.FanOut}",
                    $"Instability: {coupling.Instability:F2}",
                    $"Distance from main sequence: {coupling.DistanceFromMainSequence:F2}"
                };

                var metrics = new Dictionary<string, object>
                {
                    ["FanIn"] = coupling.FanIn,
                    ["FanOut"] = coupling.FanOut,
                    ["Instability"] = coupling.Instability,
                    ["TotalCoupling"] = totalCoupling
                };

                var severity = totalCoupling > 25 ? SeverityLevel.High : SeverityLevel.Medium;

                smells.Add(CreateSmell(
                    coupling.NodeId,
                    node.Name,
                    "Type has excessive coupling and is difficult to change or test",
                    evidence,
                    metrics,
                    CreateLocation(),
                    severity));
            }
        }

        return smells;
    }
}