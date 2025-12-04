using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Options for configuring a review execution
/// </summary>
public sealed class ReviewOptions
{
    public bool EnableMLClassification { get; set; } = true;
    public bool EnableEmbeddingAnalysis { get; set; } = true;
    public bool EnableLLMSuggestions { get; set; } = false;
    public int MaxConcurrentAnalysis { get; set; } = Environment.ProcessorCount;
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(30);
    public SeverityThreshold MinimumSeverity { get; set; } = SeverityThreshold.Low;
}
