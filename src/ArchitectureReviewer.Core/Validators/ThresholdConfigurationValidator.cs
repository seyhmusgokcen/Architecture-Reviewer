using ArchitectureReviewer.Core.Configuration;
using FluentValidation;

namespace ArchitectureReviewer.Core.Validators;

/// <summary>
/// Validator for ThresholdConfiguration
/// </summary>
public sealed class ThresholdConfigurationValidator : AbstractValidator<ThresholdConfiguration>
{
    public ThresholdConfigurationValidator()
    {
        RuleFor(x => x.MaxCyclomaticComplexity).GreaterThan(0).LessThanOrEqualTo(100);
        RuleFor(x => x.MaxMethodLength).GreaterThan(0).LessThanOrEqualTo(1000);
        RuleFor(x => x.MaxClassLength).GreaterThan(0);
        RuleFor(x => x.MaxParameterCount).GreaterThan(0).LessThanOrEqualTo(20);
        RuleFor(x => x.MaxConstructorDependencies).GreaterThan(0).LessThanOrEqualTo(20);
        RuleFor(x => x.MaxCouplingDensity).GreaterThan(0).LessThanOrEqualTo(1.0);
        RuleFor(x => x.MinCohesion).GreaterThanOrEqualTo(0).LessThanOrEqualTo(1.0);
        RuleFor(x => x.MaxInheritanceDepth).GreaterThan(0).LessThanOrEqualTo(10);
        RuleFor(x => x.MaxCycleDepth).GreaterThan(0).LessThanOrEqualTo(10);
    }
}