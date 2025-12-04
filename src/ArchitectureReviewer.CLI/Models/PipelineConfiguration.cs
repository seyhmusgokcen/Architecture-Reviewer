namespace ArchitectureReviewer.CLI.Models;

/// <summary>
/// CI/CD pipeline configuration
/// </summary>
public sealed class PipelineConfiguration
{
    public int MaxCriticalSmells { get; set; } = 0;
    public int MaxCriticalViolations { get; set; } = 0;
    public double MinHealthScore { get; set; } = 70.0;
    public bool FailOnWarnings { get; set; } = false;
    public bool PublishReports { get; set; } = true;
}