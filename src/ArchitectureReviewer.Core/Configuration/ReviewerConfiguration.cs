namespace ArchitectureReviewer.Core.Configuration;

/// <summary>
/// Root configuration for the architecture reviewer
/// </summary>
public sealed class ReviewerConfiguration
{
    public required AnalysisConfiguration Analysis { get; init; }
    public required RulesConfiguration Rules { get; init; }
    public required MLConfiguration MachineLearning { get; init; }
    public required EmbeddingsConfiguration Embeddings { get; init; }
    public required LLMConfiguration LLM { get; init; }
    public required LoggingConfiguration Logging { get; init; }
}