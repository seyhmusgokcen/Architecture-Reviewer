using ArchitectureReviewer.Core.Configuration;
using FluentValidation;

namespace ArchitectureReviewer.Core.Validators;

/// <summary>
/// Validator for ReviewerConfiguration
/// </summary>
public sealed class ReviewerConfigurationValidator : AbstractValidator<ReviewerConfiguration>
{
    public ReviewerConfigurationValidator()
    {
        RuleFor(x => x.Analysis).NotNull().SetValidator(new AnalysisConfigurationValidator());
        RuleFor(x => x.Rules).NotNull().SetValidator(new RulesConfigurationValidator());
        RuleFor(x => x.MachineLearning).NotNull().SetValidator(new MLConfigurationValidator());
        RuleFor(x => x.Embeddings).NotNull().SetValidator(new EmbeddingsConfigurationValidator());
        RuleFor(x => x.LLM).NotNull().SetValidator(new LLMConfigurationValidator());
        RuleFor(x => x.Logging).NotNull().SetValidator(new LoggingConfigurationValidator());
    }
}