namespace ArchitectureReviewer.Core.Configuration;

/// <summary>
/// Configuration for code analysis
/// </summary>
public sealed class AnalysisConfiguration
{
    public int MaxConcurrentProjects { get; set; } = 4;
    public bool AnalyzeTests { get; set; } = false;
    public bool AnalyzeGeneratedCode { get; set; } = false;
    public IReadOnlyList<string> ExcludedNamespaces { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> ExcludedProjects { get; set; } = Array.Empty<string>();
    public int MinimumTypeComplexity { get; set; } = 1;
    public int MinimumMethodComplexity { get; set; } = 1;
}