using ArchitectureReviewer.Core.Configuration;
using FluentValidation;

namespace ArchitectureReviewer.Core.Validators;

/// <summary>
/// Validator for MLConfiguration
/// </summary>
public sealed class MLConfigurationValidator : AbstractValidator<MLConfiguration>
{
    public MLConfigurationValidator()
    {
        RuleFor(x => x.ModelStoragePath).NotEmpty();
        RuleFor(x => x.SmellClassifier).NotNull();
        RuleFor(x => x.SeverityClassifier).NotNull();
        RuleFor(x => x.HotspotDetector).NotNull();
    }
}