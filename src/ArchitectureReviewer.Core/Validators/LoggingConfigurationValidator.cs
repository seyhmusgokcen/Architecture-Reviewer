using ArchitectureReviewer.Core.Configuration;
using FluentValidation;

namespace ArchitectureReviewer.Core.Validators;

/// <summary>
/// Validator for LoggingConfiguration
/// </summary>
public sealed class LoggingConfigurationValidator : AbstractValidator<LoggingConfiguration>
{
    public LoggingConfigurationValidator()
    {
        RuleFor(x => x.MinimumLevel).NotEmpty().Must(x => new[] { "Verbose", "Debug", "Information", "Warning", "Error", "Fatal" }.Contains(x));
        RuleFor(x => x.LogFilePath).NotEmpty().When(x => x.WriteToFile);
        RuleFor(x => x.RetainedFileCountLimit).GreaterThan(0);
    }
}