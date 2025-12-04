using ArchitectureReviewer.CLI.Enums;
using ArchitectureReviewer.CLI.Models;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using Microsoft.Extensions.Logging;
using Spectre.Console;

namespace ArchitectureReviewer.CLI.CICD;

/// <summary>
/// Simulates CI/CD pipeline integration for architecture reviews
/// </summary>
public sealed class PipelineSimulator
{
    private readonly ILogger<PipelineSimulator> _logger;

    public PipelineSimulator(ILogger<PipelineSimulator> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Simulates a CI/CD pipeline run
    /// </summary>
    public async Task<PipelineResult> RunPipelineAsync(ArchitectureReviewResult reviewResult, PipelineConfiguration config, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting CI/CD pipeline simulation");

        var stages = new List<PipelineStage>();

        stages.Add(await RunStageAsync(
            "Checkout",
            () => SimulateCheckout(),
            cancellationToken));

        stages.Add(await RunStageAsync(
            "Build",
            () => SimulateBuild(),
            cancellationToken));

        stages.Add(await RunStageAsync(
            "Architecture Scan",
            () => SimulateArchitectureScan(reviewResult),
            cancellationToken));

        stages.Add(await RunStageAsync(
            "Quality Gate",
            () => EvaluateQualityGate(reviewResult, config),
            cancellationToken));

        stages.Add(await RunStageAsync(
            "Publish Results",
            () => SimulatePublish(reviewResult),
            cancellationToken));

        var overallStatus = stages.All(s => s.Status == StageStatus.Passed)
            ? PipelineStatus.Success
            : stages.Any(s => s.Status == StageStatus.Failed)
                ? PipelineStatus.Failed
                : PipelineStatus.Warning;

        return new PipelineResult
        {
            Status = overallStatus,
            Stages = stages,
            Duration = stages.Sum(s => s.Duration.TotalSeconds),
            Timestamp = DateTime.UtcNow
        };
    }

    private async Task<PipelineStage> RunStageAsync(string name, Func<Task<StageResult>> action, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Running stage: {StageName}", name);

        var startTime = DateTime.UtcNow;

        var result = await action();

        var duration = DateTime.UtcNow - startTime;

        return new PipelineStage
        {
            Name = name,
            Status = result.Status,
            Duration = duration,
            Messages = result.Messages,
            Artifacts = result.Artifacts
        };
    }

    private async Task<StageResult> SimulateCheckout()
    {
        await Task.Delay(100);

        return new StageResult
        {
            Status = StageStatus.Passed,
            Messages = new List<string>
            {
                "Repository checked out successfully",
                "Branch: main",
                "Commit: abc123def456"
            },
            Artifacts = new List<string>()
        };
    }

    private async Task<StageResult> SimulateBuild()
    {
        await Task.Delay(200);

        return new StageResult
        {
            Status = StageStatus.Passed,
            Messages = new List<string>
            {
                "Solution restored successfully",
                "Build completed: 0 warnings, 0 errors",
                "All tests passed: 125/125"
            },
            Artifacts = new List<string>()
        };
    }

    private async Task<StageResult> SimulateArchitectureScan(ArchitectureReviewResult reviewResult)
    {
        await Task.Delay(150);

        var messages = new List<string>
        {
            $"Analyzed {reviewResult.AnalysisResult.Types.Count} types",
            $"Detected {reviewResult.DetectedSmells.Count} architecture smells",
            $"Found {reviewResult.RuleViolations.Count} rule violations",
            $"Health score: {reviewResult.HealthScore.Score:F1} (Grade: {reviewResult.HealthScore.Grade})"
        };

        var criticalIssues = reviewResult.DetectedSmells.Count(s => s.Severity == SeverityLevel.Critical) +
                            reviewResult.RuleViolations.Count(v => v.Severity == SeverityLevel.Critical);

        var status = criticalIssues > 0 ? StageStatus.Warning : StageStatus.Passed;

        return new StageResult
        {
            Status = status,
            Messages = messages,
            Artifacts = new List<string>
            {
                "architecture-review.json",
                "architecture-report.html"
            }
        };
    }

    private async Task<StageResult> EvaluateQualityGate(ArchitectureReviewResult reviewResult, PipelineConfiguration config)
    {
        await Task.Delay(100);

        var messages = new List<string>();
        var violations = new List<string>();

        var criticalSmells = reviewResult.DetectedSmells.Count(s => s.Severity == SeverityLevel.Critical);
        if (criticalSmells > config.MaxCriticalSmells)
        {
            violations.Add($"Critical smells: {criticalSmells} exceeds limit of {config.MaxCriticalSmells}");
        }
        else
        {
            messages.Add($"✓ Critical smells: {criticalSmells}/{config.MaxCriticalSmells}");
        }

        var criticalViolations = reviewResult.RuleViolations.Count(v => v.Severity == SeverityLevel.Critical);
        if (criticalViolations > config.MaxCriticalViolations)
        {
            violations.Add($"Critical violations: {criticalViolations} exceeds limit of {config.MaxCriticalViolations}");
        }
        else
        {
            messages.Add($"✓ Critical violations: {criticalViolations}/{config.MaxCriticalViolations}");
        }

        if (reviewResult.HealthScore.Score < config.MinHealthScore)
        {
            violations.Add($"Health score: {reviewResult.HealthScore.Score:F1} below minimum of {config.MinHealthScore}");
        }
        else
        {
            messages.Add($"✓ Health score: {reviewResult.HealthScore.Score:F1} >= {config.MinHealthScore}");
        }

        var status = violations.Any() ? StageStatus.Failed : StageStatus.Passed;

        if (violations.Any())
        {
            messages.AddRange(violations.Select(v => $"✗ {v}"));
        }

        return new StageResult
        {
            Status = status,
            Messages = messages,
            Artifacts = new List<string>()
        };
    }

    private async Task<StageResult> SimulatePublish(ArchitectureReviewResult reviewResult)
    {
        await Task.Delay(100);

        return new StageResult
        {
            Status = StageStatus.Passed,
            Messages = new List<string>
            {
                "Results published to artifact repository",
                $"Report URL: https://artifacts.example.com/review-{Guid.NewGuid():N}",
                "Notifications sent to team channels"
            },
            Artifacts = new List<string>
            {
                "review-summary.md",
                "metrics.json",
                "trends.csv"
            }
        };
    }

    /// <summary>
    /// Displays pipeline execution in console
    /// </summary>
    public void DisplayPipelineResults(PipelineResult result)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Rule("[bold blue]CI/CD Pipeline Results[/]"));
        AnsiConsole.WriteLine();

        var tree = new Tree($"Pipeline: [{GetStatusColor(result.Status)}]{result.Status}[/]");

        foreach (var stage in result.Stages)
        {
            var stageNode = tree.AddNode($"[{GetStatusColor(stage.Status)}]{GetStatusIcon(stage.Status)}[/] {stage.Name} ({stage.Duration.TotalSeconds:F1}s)");

            foreach (var message in stage.Messages)
            {
                stageNode.AddNode($"[dim]{message}[/]");
            }

            if (stage.Artifacts.Any())
            {
                var artifactsNode = stageNode.AddNode("[dim]Artifacts:[/]");
                foreach (var artifact in stage.Artifacts)
                {
                    artifactsNode.AddNode($"[dim]📄 {artifact}[/]");
                }
            }
        }

        AnsiConsole.Write(tree);
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"[dim]Total duration: {result.Duration:F1}s[/]");
    }

    private string GetStatusColor(PipelineStatus status)
    {
        return status switch
        {
            PipelineStatus.Success => "green",
            PipelineStatus.Failed => "red",
            PipelineStatus.Warning => "yellow",
            _ => "grey"
        };
    }

    private string GetStatusColor(StageStatus status)
    {
        return status switch
        {
            StageStatus.Passed => "green",
            StageStatus.Failed => "red",
            StageStatus.Warning => "yellow",
            _ => "grey"
        };
    }

    private string GetStatusIcon(StageStatus status)
    {
        return status switch
        {
            StageStatus.Passed => "✓",
            StageStatus.Failed => "✗",
            StageStatus.Warning => "⚠",
            _ => "○"
        };
    }
}