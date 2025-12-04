using ArchitectureReviewer.Core.Configuration;
using FluentValidation;

namespace ArchitectureReviewer.Core.Validators;

/// <summary>
/// Validator for AnalysisConfiguration
/// </summary>
public sealed class AnalysisConfigurationValidator : AbstractValidator<AnalysisConfiguration>
{
    public AnalysisConfigurationValidator()
    {
        RuleFor(x => x.MaxConcurrentProjects).GreaterThan(0).LessThanOrEqualTo(32);
        RuleFor(x => x.MinimumTypeComplexity).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MinimumMethodComplexity).GreaterThanOrEqualTo(0);
    }
}