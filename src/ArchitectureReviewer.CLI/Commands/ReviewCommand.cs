using System.CommandLine;
using ArchitectureReviewer.Core.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace ArchitectureReviewer.CLI.Commands;

/// <summary>
/// Command to run architecture review on a solution
/// </summary>
public sealed class ReviewCommand : Command
{
    public ReviewCommand() : base("review", "Run architecture review on a .NET solution")
    {
        var solutionArgument = new Argument<string>(
            "solution",
            "Path to the .sln file");

        var outputOption = new Option<string>(
            new[] { "--output", "-o" },
            "Output directory for results")
        {
            IsRequired = false
        };
        outputOption.SetDefaultValue("./review-results");

        var formatOption = new Option<string>(
            new[] { "--format", "-f" },
            "Output format (json, html, markdown)")
        {
            IsRequired = false
        };
        formatOption.SetDefaultValue("json");

        var enableMLOption = new Option<bool>(
            "--enable-ml",
            "Enable ML classification")
        {
            IsRequired = false
        };
        enableMLOption.SetDefaultValue(false);

        var enableLLMOption = new Option<bool>(
            "--enable-llm",
            "Enable LLM suggestions")
        {
            IsRequired = false
        };
        enableLLMOption.SetDefaultValue(false);

        var minSeverityOption = new Option<string>(
            "--min-severity",
            "Minimum severity level (info, low, medium, high, critical)")
        {
            IsRequired = false
        };
        minSeverityOption.SetDefaultValue("low");

        AddArgument(solutionArgument);
        AddOption(outputOption);
        AddOption(formatOption);
        AddOption(enableMLOption);
        AddOption(enableLLMOption);
        AddOption(minSeverityOption);

        this.SetHandler(async (context) =>
        {
            var solutionPath = context.ParseResult.GetValueForArgument(solutionArgument);
            var output = context.ParseResult.GetValueForOption(outputOption);
            var format = context.ParseResult.GetValueForOption(formatOption);
            var enableML = context.ParseResult.GetValueForOption(enableMLOption);
            var enableLLM = context.ParseResult.GetValueForOption(enableLLMOption);
            var minSeverity = context.ParseResult.GetValueForOption(minSeverityOption);

            // Get service provider from BindingContext
            var serviceProvider = context.BindingContext.GetService(typeof(IServiceProvider)) as IServiceProvider;
            if (serviceProvider == null)
            {
                throw new InvalidOperationException("Service provider not configured");
            }

            var executor = serviceProvider.GetRequiredService<ReviewCommandExecutor>();

            await executor.ExecuteAsync(
                solutionPath!,
                output!,
                format!,
                enableML,
                enableLLM,
                ParseSeverity(minSeverity!),
                context.GetCancellationToken());
        });
    }

    private static SeverityThreshold ParseSeverity(string severity)
    {
        return severity.ToLowerInvariant() switch
        {
            "info" => SeverityThreshold.Low,
            "low" => SeverityThreshold.Low,
            "medium" => SeverityThreshold.Medium,
            "high" => SeverityThreshold.High,
            "critical" => SeverityThreshold.Critical,
            _ => SeverityThreshold.Low
        };
    }
}
