using ArchitectureReviewer.Core.Configuration;
using FluentValidation;

namespace ArchitectureReviewer.Core.Validators;

/// <summary>
/// Validator for RulesConfiguration
/// </summary>
public sealed class RulesConfigurationValidator : AbstractValidator<RulesConfiguration>
{
    public RulesConfigurationValidator()
    {
        RuleFor(x => x.LayerRules).NotNull();
        RuleFor(x => x.CouplingRules).NotNull();
        RuleFor(x => x.NamingRules).NotNull();
        RuleFor(x => x.CustomRules).NotNull();
        RuleFor(x => x.Thresholds).NotNull().SetValidator(new ThresholdConfigurationValidator());
    }
}