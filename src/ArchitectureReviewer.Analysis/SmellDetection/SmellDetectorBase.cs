using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Analysis.SmellDetection;

/// <summary>
/// Base class for architecture smell detectors
/// </summary>
public abstract class SmellDetectorBase
{
    protected abstract SmellType SmellType { get; }
    protected abstract string SmellTitle { get; }
    protected abstract SeverityLevel DefaultSeverity { get; }

    protected ArchitectureSmell CreateSmell(
        string componentId,
        string componentName,
        string description,
        IReadOnlyList<string> evidence,
        IReadOnlyDictionary<string, object> metrics,
        Location location,
        SeverityLevel? severity = null)
    {
        return new ArchitectureSmell
        {
            SmellId = Guid.NewGuid().ToString(),
            Type = SmellType,
            Title = SmellTitle,
            Description = description,
            Severity = severity ?? DefaultSeverity,
            AffectedComponentId = componentId,
            AffectedComponentName = componentName,
            Evidence = evidence,
            Metrics = metrics,
            Location = location
        };
    }

    protected static Location CreateLocation(string filePath = "")
    {
        return new Location
        {
            FilePath = filePath,
            StartLine = 0,
            EndLine = 0,
            StartColumn = 0,
            EndColumn = 0
        };
    }
}

/// <summary>
/// Context for smell detection
/// </summary>
public sealed class SmellDetectionContext
{
    public required CodeAnalysisResult AnalysisResult { get; init; }
    public required DependencyGraph Graph { get; init; }
    public required GraphMetrics Metrics { get; init; }
}