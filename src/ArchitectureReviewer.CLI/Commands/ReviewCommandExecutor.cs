using System.Diagnostics;
using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using Microsoft.Extensions.Logging;
using Spectre.Console;

namespace ArchitectureReviewer.CLI.Commands;

/// <summary>
/// Executes the review command
/// </summary>
public sealed class ReviewCommandExecutor
{
    private readonly ILogger<ReviewCommandExecutor> _logger;
    private readonly ISolutionLoader _solutionLoader;
    private readonly ICodeAnalysisService _codeAnalysis;
    private readonly IDependencyGraphBuilder _graphBuilder;
    private readonly IGraphAlgorithmService _graphAlgorithms;
    private readonly IArchitectureSmellDetector _smellDetector;
    private readonly IRuleEngine _ruleEngine;
    private readonly ILLMSuggestionService? _llmService;
    private readonly IReportGenerator _reportGenerator;

    public ReviewCommandExecutor(
        ILogger<ReviewCommandExecutor> logger,
        ISolutionLoader solutionLoader,
        ICodeAnalysisService codeAnalysis,
        IDependencyGraphBuilder graphBuilder,
        IGraphAlgorithmService graphAlgorithms,
        IArchitectureSmellDetector smellDetector,
        IRuleEngine ruleEngine,
        IReportGenerator reportGenerator,
        ILLMSuggestionService? llmService = null)
    {
        _logger = logger;
        _solutionLoader = solutionLoader;
        _codeAnalysis = codeAnalysis;
        _graphBuilder = graphBuilder;
        _graphAlgorithms = graphAlgorithms;
        _smellDetector = smellDetector;
        _ruleEngine = ruleEngine;
        _reportGenerator = reportGenerator;
        _llmService = llmService;
    }

    public async Task ExecuteAsync(string solutionPath, string outputDir, string format, bool enableML, bool enableLLM, SeverityThreshold minSeverity, CancellationToken cancellationToken)
    {
        var startTime = DateTime.UtcNow;
        var stopwatch = Stopwatch.StartNew();

        AnsiConsole.Write(new FigletText("Architecture Reviewer")
            .LeftJustified()
            .Color(Color.Blue));

        AnsiConsole.MarkupLine($"[bold]Analyzing:[/] {solutionPath}");
        AnsiConsole.WriteLine();

        ArchitectureReviewResult? result = null;

        await AnsiConsole.Status()
            .StartAsync("Running analysis...", async ctx =>
            {
                ctx.Spinner(Spinner.Known.Dots);
                ctx.Status("Loading solution...");
                var workspace = await _solutionLoader.LoadSolutionAsync(solutionPath, cancellationToken);
                AnsiConsole.MarkupLine($"[green]✓[/] Loaded {workspace.Projects.Count} projects");

                ctx.Status("Analyzing code...");
                var analysisResult = await _codeAnalysis.AnalyzeWorkspaceAsync(workspace, cancellationToken);
                AnsiConsole.MarkupLine($"[green]✓[/] Analyzed {analysisResult.Types.Count} types");

                ctx.Status("Building dependency graph...");
                var graph = _graphBuilder.BuildGraph(analysisResult);
                AnsiConsole.MarkupLine($"[green]✓[/] Graph: {graph.Nodes.Count} nodes, {graph.Edges.Count} edges");

                ctx.Status("Computing graph metrics...");
                var metrics = _graphAlgorithms.ComputeMetrics(graph);
                AnsiConsole.MarkupLine($"[green]✓[/] Found {metrics.Cycles.Count} cycles, {metrics.Hotspots.Count} hotspots");

                ctx.Status("Detecting architecture smells...");
                var smells = await _smellDetector.DetectSmellsAsync(analysisResult, graph, metrics, cancellationToken);
                var filteredSmells = smells.Where(s => s.Severity >= (SeverityLevel)minSeverity).ToList();
                AnsiConsole.MarkupLine($"[green]✓[/] Detected {filteredSmells.Count} smells (filtered by severity)");

                ctx.Status("Evaluating compliance rules...");
                var violations = await _ruleEngine.EvaluateRulesAsync(analysisResult, graph, metrics, cancellationToken);
                var filteredViolations = violations.Where(v => v.Severity >= (SeverityLevel)minSeverity).ToList();
                AnsiConsole.MarkupLine($"[green]✓[/] Found {filteredViolations.Count} rule violations");

                IReadOnlyList<ArchitectureSuggestion>? suggestions = null;
                if (enableLLM && _llmService != null)
                {
                    ctx.Status("Generating suggestions...");
                    suggestions = await _llmService.GenerateSuggestionsAsync(
                        filteredSmells, filteredViolations, analysisResult, cancellationToken);
                    AnsiConsole.MarkupLine($"[green]✓[/] Generated {suggestions.Count} suggestions");
                }

                var healthScore = CalculateHealthScore(filteredSmells, filteredViolations, metrics);

                result = new ArchitectureReviewResult
                {
                    SolutionPath = solutionPath,
                    ReviewTimestamp = startTime,
                    Duration = stopwatch.Elapsed,
                    AnalysisResult = analysisResult,
                    DependencyGraph = graph,
                    GraphMetrics = metrics,
                    DetectedSmells = filteredSmells,
                    RuleViolations = filteredViolations,
                    Suggestions = suggestions,
                    HealthScore = healthScore
                };
            });

        stopwatch.Stop();

        if (result != null)
        {
            DisplaySummary(result);

            Directory.CreateDirectory(outputDir);

            var reportFormat = format.ToLowerInvariant() switch
            {
                "json" => ReportFormat.Json,
                "html" => ReportFormat.Html,
                "markdown" => ReportFormat.Markdown,
                _ => ReportFormat.Json
            };

            await _reportGenerator.ExportAsync(result, outputDir, reportFormat, cancellationToken);

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine($"[green]✓[/] Results exported to: {outputDir}");
        }

        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"[dim]Completed in {stopwatch.Elapsed.TotalSeconds:F2}s[/]");
    }

    private void DisplaySummary(ArchitectureReviewResult result)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Rule("[bold blue]Review Summary[/]"));
        AnsiConsole.WriteLine();

        var table = new Table();
        table.Border(TableBorder.Rounded);
        table.AddColumn("Metric");
        table.AddColumn(new TableColumn("Value").Centered());

        table.AddRow("Health Score", $"[{GetHealthColor(result.HealthScore.Grade)}]{result.HealthScore.Score:F1}[/]");
        table.AddRow("Grade", $"[{GetHealthColor(result.HealthScore.Grade)}]{result.HealthScore.Grade}[/]");
        table.AddRow("Types Analyzed", result.AnalysisResult.Types.Count.ToString());
        table.AddRow("Architecture Smells", FormatSmellCount(result.DetectedSmells));
        table.AddRow("Rule Violations", FormatViolationCount(result.RuleViolations));
        table.AddRow("Dependency Cycles", result.GraphMetrics.Cycles.Count.ToString());
        table.AddRow("Hotspots", result.GraphMetrics.Hotspots.Count.ToString());

        AnsiConsole.Write(table);

        if (result.DetectedSmells.Any())
        {
            AnsiConsole.WriteLine();
            DisplayTopSmells(result.DetectedSmells.Take(5).ToList());
        }
    }

    private void DisplayTopSmells(List<ArchitectureSmell> smells)
    {
        AnsiConsole.Write(new Rule("[bold yellow]Top Architecture Issues[/]"));
        AnsiConsole.WriteLine();

        foreach (var smell in smells)
        {
            var severityColor = smell.Severity switch
            {
                SeverityLevel.Critical => "red",
                SeverityLevel.High => "orange1",
                SeverityLevel.Medium => "yellow",
                _ => "grey"
            };

            AnsiConsole.MarkupLine($"[{severityColor}]●[/] [{severityColor}]{smell.Severity}[/]: {smell.Title}");
            AnsiConsole.MarkupLine($"   [dim]Component: {smell.AffectedComponentName}[/]");
            AnsiConsole.WriteLine();
        }
    }

    private OverallHealthScore CalculateHealthScore( IReadOnlyList<ArchitectureSmell> smells, IReadOnlyList<RuleViolation> violations, GraphMetrics metrics)
    {
        var score = 100.0;

        score -= smells.Count(s => s.Severity == SeverityLevel.Critical) * 10;
        score -= smells.Count(s => s.Severity == SeverityLevel.High) * 5;
        score -= smells.Count(s => s.Severity == SeverityLevel.Medium) * 2;
        score -= smells.Count(s => s.Severity == SeverityLevel.Low) * 0.5;

        score -= violations.Count(v => v.Severity == SeverityLevel.Critical) * 8;
        score -= violations.Count(v => v.Severity == SeverityLevel.High) * 4;
        score -= violations.Count(v => v.Severity == SeverityLevel.Medium) * 1;

        score -= metrics.Cycles.Count * 3;
        score -= metrics.Hotspots.Count * 2;

        score = Math.Max(0, Math.Min(100, score));

        var grade = score switch
        {
            >= 90 => HealthGrade.A,
            >= 80 => HealthGrade.B,
            >= 70 => HealthGrade.C,
            >= 60 => HealthGrade.D,
            _ => HealthGrade.F
        };

        return new OverallHealthScore
        {
            Score = score,
            Grade = grade,
            CategoryScores = new Dictionary<string, double>
            {
                ["Smells"] = Math.Max(0, 100 - smells.Count * 2),
                ["Violations"] = Math.Max(0, 100 - violations.Count * 3),
                ["Cycles"] = Math.Max(0, 100 - metrics.Cycles.Count * 5),
                ["Hotspots"] = Math.Max(0, 100 - metrics.Hotspots.Count * 4)
            }
        };
    }

    private string GetHealthColor(HealthGrade grade)
    {
        return grade switch
        {
            HealthGrade.A => "green",
            HealthGrade.B => "blue",
            HealthGrade.C => "yellow",
            HealthGrade.D => "orange1",
            HealthGrade.F => "red",
            _ => "grey"
        };
    }

    private string FormatSmellCount(IReadOnlyList<ArchitectureSmell> smells)
    {
        var critical = smells.Count(s => s.Severity == SeverityLevel.Critical);
        var high = smells.Count(s => s.Severity == SeverityLevel.High);
        var medium = smells.Count(s => s.Severity == SeverityLevel.Medium);

        return $"{smells.Count} ([red]{critical}[/] critical, [orange1]{high}[/] high, [yellow]{medium}[/] medium)";
    }

    private string FormatViolationCount(IReadOnlyList<RuleViolation> violations)
    {
        var critical = violations.Count(v => v.Severity == SeverityLevel.Critical);
        var high = violations.Count(v => v.Severity == SeverityLevel.High);

        return $"{violations.Count} ([red]{critical}[/] critical, [orange1]{high}[/] high)";
    }
}