using ArchitectureReviewer.Core.Configuration;
using FluentValidation;

namespace ArchitectureReviewer.Core.Validators;

/// <summary>
/// Validator for LLMConfiguration
/// </summary>
public sealed class LLMConfigurationValidator : AbstractValidator<LLMConfiguration>
{
    public LLMConfigurationValidator()
    {
        RuleFor(x => x.MaxTokens).GreaterThan(0).LessThanOrEqualTo(8000);
        RuleFor(x => x.Temperature).GreaterThanOrEqualTo(0).LessThanOrEqualTo(2.0);
        RuleFor(x => x.MaxRetries).GreaterThanOrEqualTo(0).LessThanOrEqualTo(10);
        RuleFor(x => x.RetryDelayMs).GreaterThan(0);
        RuleFor(x => x.TimeoutSeconds).GreaterThan(0);
        RuleFor(x => x.PIIPatterns).NotNull();
    }
}