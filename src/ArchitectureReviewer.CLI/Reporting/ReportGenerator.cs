using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.CLI.Reporting;

/// <summary>
/// Generates reports in multiple formats
/// </summary>
public sealed class ReportGenerator : IReportGenerator
{
    private readonly ILogger<ReportGenerator> _logger;

    public ReportGenerator(ILogger<ReportGenerator> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task ExportAsync(
        ArchitectureReviewResult result,
        string outputPath,
        ReportFormat format,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Exporting report to {Path} in {Format} format", outputPath, format);

        switch (format)
        {
            case ReportFormat.Json:
                await ExportJsonAsync(result, outputPath, cancellationToken);
                break;
            case ReportFormat.Html:
                await ExportHtmlAsync(result, outputPath, cancellationToken);
                break;
            case ReportFormat.Markdown:
                await ExportMarkdownAsync(result, outputPath, cancellationToken);
                break;
            default:
                throw new ArgumentException($"Unsupported format: {format}");
        }

        _logger.LogInformation("Report exported successfully");
    }

    private async Task ExportJsonAsync(
        ArchitectureReviewResult result,
        string outputPath,
        CancellationToken cancellationToken)
    {
        var jsonPath = Path.Combine(outputPath, "architecture-review.json");

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter() }
        };

        var json = JsonSerializer.Serialize(result, options);
        await File.WriteAllTextAsync(jsonPath, json, cancellationToken);

        _logger.LogInformation("JSON report saved to {Path}", jsonPath);
    }

    private async Task ExportHtmlAsync(
        ArchitectureReviewResult result,
        string outputPath,
        CancellationToken cancellationToken)
    {
        var htmlPath = Path.Combine(outputPath, "architecture-report.html");

        var html = GenerateHtmlReport(result);
        await File.WriteAllTextAsync(htmlPath, html, cancellationToken);

        _logger.LogInformation("HTML report saved to {Path}", htmlPath);
    }

    private async Task ExportMarkdownAsync(
        ArchitectureReviewResult result,
        string outputPath,
        CancellationToken cancellationToken)
    {
        var mdPath = Path.Combine(outputPath, "architecture-report.md");

        var markdown = GenerateMarkdownReport(result);
        await File.WriteAllTextAsync(mdPath, markdown, cancellationToken);

        _logger.LogInformation("Markdown report saved to {Path}", mdPath);
    }

    private string GenerateHtmlReport(ArchitectureReviewResult result)
    {
        var html = new StringBuilder();

        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html lang=\"en\">");
        html.AppendLine("<head>");
        html.AppendLine("    <meta charset=\"UTF-8\">");
        html.AppendLine("    <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
        html.AppendLine("    <title>Architecture Review Report</title>");
        html.AppendLine("    <style>");
        html.AppendLine(GetHtmlStyles());
        html.AppendLine("    </style>");
        html.AppendLine("</head>");
        html.AppendLine("<body>");
        html.AppendLine("    <div class=\"container\">");
        html.AppendLine("        <header>");
        html.AppendLine("            <h1>Architecture Review Report</h1>");
        html.AppendLine($"            <p class=\"subtitle\">Generated: {result.ReviewTimestamp:yyyy-MM-dd HH:mm:ss}</p>");
        html.AppendLine("        </header>");

        html.AppendLine(GenerateHtmlSummarySection(result));
        html.AppendLine(GenerateHtmlSmellsSection(result.DetectedSmells));
        html.AppendLine(GenerateHtmlViolationsSection(result.RuleViolations));
        html.AppendLine(GenerateHtmlMetricsSection(result.GraphMetrics));

        html.AppendLine("    </div>");
        html.AppendLine("</body>");
        html.AppendLine("</html>");

        return html.ToString();
    }

    private string GetHtmlStyles()
    {
        return @"
            * { margin: 0; padding: 0; box-sizing: border-box; }
            body { font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background: #f5f5f5; color: #333; line-height: 1.6; }
            .container { max-width: 1200px; margin: 0 auto; padding: 20px; }
            header { background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 40px; border-radius: 10px; margin-bottom: 30px; }
            header h1 { font-size: 2.5em; margin-bottom: 10px; }
            .subtitle { opacity: 0.9; }
            .section { background: white; padding: 30px; margin-bottom: 20px; border-radius: 8px; box-shadow: 0 2px 4px rgba(0,0,0,0.1); }
            .section h2 { color: #667eea; margin-bottom: 20px; border-bottom: 2px solid #667eea; padding-bottom: 10px; }
            .metric-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 20px; margin: 20px 0; }
            .metric-card { background: #f8f9fa; padding: 20px; border-radius: 8px; text-align: center; }
            .metric-value { font-size: 2em; font-weight: bold; color: #667eea; }
            .metric-label { color: #666; margin-top: 5px; }
            .smell-item { border-left: 4px solid #dc3545; padding: 15px; margin: 10px 0; background: #fff5f5; border-radius: 4px; }
            .smell-item.high { border-left-color: #fd7e14; background: #fff8f0; }
            .smell-item.medium { border-left-color: #ffc107; background: #fffdf0; }
            .smell-title { font-weight: bold; font-size: 1.1em; margin-bottom: 5px; }
            .smell-component { color: #666; font-size: 0.9em; margin-bottom: 10px; }
            .smell-evidence { font-size: 0.9em; color: #666; margin-top: 10px; }
            .grade { display: inline-block; padding: 10px 20px; border-radius: 50px; font-weight: bold; font-size: 1.5em; }
            .grade-A { background: #28a745; color: white; }
            .grade-B { background: #17a2b8; color: white; }
            .grade-C { background: #ffc107; color: #333; }
            .grade-D { background: #fd7e14; color: white; }
            .grade-F { background: #dc3545; color: white; }
            .severity { display: inline-block; padding: 4px 8px; border-radius: 4px; font-size: 0.85em; font-weight: bold; }
            .severity-critical { background: #dc3545; color: white; }
            .severity-high { background: #fd7e14; color: white; }
            .severity-medium { background: #ffc107; color: #333; }
            .severity-low { background: #6c757d; color: white; }
        ";
    }

    private string GenerateHtmlSummarySection(ArchitectureReviewResult result)
    {
        var html = new StringBuilder();

        html.AppendLine("        <div class=\"section\">");
        html.AppendLine("            <h2>Executive Summary</h2>");
        html.AppendLine($"            <p><strong>Solution:</strong> {result.SolutionPath}</p>");
        html.AppendLine($"            <p><strong>Duration:</strong> {result.Duration.TotalSeconds:F2}s</p>");
        html.AppendLine($"            <p><strong>Health Grade:</strong> <span class=\"grade grade-{result.HealthScore.Grade}\">{result.HealthScore.Grade}</span></p>");
        html.AppendLine("            <div class=\"metric-grid\">");
        html.AppendLine($"                <div class=\"metric-card\"><div class=\"metric-value\">{result.HealthScore.Score:F1}</div><div class=\"metric-label\">Health Score</div></div>");
        html.AppendLine($"                <div class=\"metric-card\"><div class=\"metric-value\">{result.DetectedSmells.Count}</div><div class=\"metric-label\">Architecture Smells</div></div>");
        html.AppendLine($"                <div class=\"metric-card\"><div class=\"metric-value\">{result.RuleViolations.Count}</div><div class=\"metric-label\">Rule Violations</div></div>");
        html.AppendLine($"                <div class=\"metric-card\"><div class=\"metric-value\">{result.GraphMetrics.Cycles.Count}</div><div class=\"metric-label\">Dependency Cycles</div></div>");
        html.AppendLine("            </div>");
        html.AppendLine("        </div>");

        return html.ToString();
    }

    private string GenerateHtmlSmellsSection(IReadOnlyList<ArchitectureSmell> smells)
    {
        var html = new StringBuilder();

        html.AppendLine("        <div class=\"section\">");
        html.AppendLine("            <h2>Architecture Smells</h2>");

        foreach (var smell in smells.OrderByDescending(s => s.Severity).Take(20))
        {
            var cssClass = smell.Severity switch
            {
                SeverityLevel.High => "high",
                SeverityLevel.Medium => "medium",
                _ => ""
            };

            html.AppendLine($"            <div class=\"smell-item {cssClass}\">");
            html.AppendLine($"                <div class=\"smell-title\">");
            html.AppendLine($"                    <span class=\"severity severity-{smell.Severity.ToString().ToLower()}\">{smell.Severity}</span>");
            html.AppendLine($"                    {smell.Title}");
            html.AppendLine($"                </div>");
            html.AppendLine($"                <div class=\"smell-component\">Component: {smell.AffectedComponentName}</div>");
            html.AppendLine($"                <div>{smell.Description}</div>");

            if (smell.Evidence.Any())
            {
                html.AppendLine($"                <div class=\"smell-evidence\">Evidence: {smell.Evidence.First()}</div>");
            }

            html.AppendLine("            </div>");
        }

        html.AppendLine("        </div>");

        return html.ToString();
    }

    private string GenerateHtmlViolationsSection(IReadOnlyList<RuleViolation> violations)
    {
        var html = new StringBuilder();

        html.AppendLine("        <div class=\"section\">");
        html.AppendLine("            <h2>Rule Violations</h2>");

        foreach (var violation in violations.OrderByDescending(v => v.Severity).Take(20))
        {
            html.AppendLine("            <div class=\"smell-item\">");
            html.AppendLine($"                <div class=\"smell-title\">");
            html.AppendLine($"                    <span class=\"severity severity-{violation.Severity.ToString().ToLower()}\">{violation.Severity}</span>");
            html.AppendLine($"                    {violation.RuleName}");
            html.AppendLine($"                </div>");
            html.AppendLine($"                <div class=\"smell-component\">Component: {violation.ViolatingComponentName}</div>");
            html.AppendLine($"                <div>{violation.Description}</div>");
            html.AppendLine($"                <div class=\"smell-evidence\">Compliance: {violation.ComplianceScore:P0}</div>");
            html.AppendLine("            </div>");
        }

        html.AppendLine("        </div>");

        return html.ToString();
    }

    private string GenerateHtmlMetricsSection(GraphMetrics metrics)
    {
        var html = new StringBuilder();

        html.AppendLine("        <div class=\"section\">");
        html.AppendLine("            <h2>Graph Metrics</h2>");
        html.AppendLine("            <div class=\"metric-grid\">");
        html.AppendLine($"                <div class=\"metric-card\"><div class=\"metric-value\">{metrics.NodeCount}</div><div class=\"metric-label\">Nodes</div></div>");
        html.AppendLine($"                <div class=\"metric-card\"><div class=\"metric-value\">{metrics.EdgeCount}</div><div class=\"metric-label\">Edges</div></div>");
        html.AppendLine($"                <div class=\"metric-card\"><div class=\"metric-value\">{metrics.Density:F3}</div><div class=\"metric-label\">Density</div></div>");
        html.AppendLine($"                <div class=\"metric-card\"><div class=\"metric-value\">{metrics.Communities.Count}</div><div class=\"metric-label\">Communities</div></div>");
        html.AppendLine("            </div>");
        html.AppendLine("        </div>");

        return html.ToString();
    }

    private string GenerateMarkdownReport(ArchitectureReviewResult result)
    {
        var md = new StringBuilder();

        md.AppendLine("# Architecture Review Report");
        md.AppendLine();
        md.AppendLine($"**Generated:** {result.ReviewTimestamp:yyyy-MM-dd HH:mm:ss}");
        md.AppendLine($"**Solution:** {result.SolutionPath}");
        md.AppendLine($"**Duration:** {result.Duration.TotalSeconds:F2}s");
        md.AppendLine();

        md.AppendLine("## Executive Summary");
        md.AppendLine();
        md.AppendLine($"- **Health Score:** {result.HealthScore.Score:F1} (Grade: {result.HealthScore.Grade})");
        md.AppendLine($"- **Architecture Smells:** {result.DetectedSmells.Count}");
        md.AppendLine($"- **Rule Violations:** {result.RuleViolations.Count}");
        md.AppendLine($"- **Dependency Cycles:** {result.GraphMetrics.Cycles.Count}");
        md.AppendLine($"- **Hotspots:** {result.GraphMetrics.Hotspots.Count}");
        md.AppendLine();

        md.AppendLine("## Top Architecture Issues");
        md.AppendLine();

        foreach (var smell in result.DetectedSmells.OrderByDescending(s => s.Severity).Take(10))
        {
            md.AppendLine($"### {smell.Title} `[{smell.Severity}]`");
            md.AppendLine();
            md.AppendLine($"**Component:** {smell.AffectedComponentName}");
            md.AppendLine();
            md.AppendLine(smell.Description);
            md.AppendLine();

            if (smell.Evidence.Any())
            {
                md.AppendLine("**Evidence:**");
                foreach (var evidence in smell.Evidence)
                {
                    md.AppendLine($"- {evidence}");
                }
                md.AppendLine();
            }
        }

        return md.ToString();
    }
}