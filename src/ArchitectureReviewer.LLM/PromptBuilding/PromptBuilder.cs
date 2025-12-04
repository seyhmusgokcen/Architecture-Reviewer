using System.Text;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.LLM.PromptBuilding;

/// <summary>
/// Builds prompts for LLM from architecture issues and evidence
/// </summary>
public sealed class PromptBuilder
{
    private readonly ILogger<PromptBuilder> _logger;

    public PromptBuilder(ILogger<PromptBuilder> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Builds a prompt for architecture smell remediation
    /// </summary>
    public string BuildSmellRemediationPrompt(ArchitectureSmell smell, CodeAnalysisResult analysisResult)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine("You are an expert software architect reviewing a .NET codebase.");
        prompt.AppendLine();
        prompt.AppendLine("# Architecture Issue Detected");
        prompt.AppendLine();
        prompt.AppendLine($"**Issue Type**: {smell.Type}");
        prompt.AppendLine($"**Severity**: {smell.Severity}");
        prompt.AppendLine($"**Title**: {smell.Title}");
        prompt.AppendLine($"**Component**: {smell.AffectedComponentName}");
        prompt.AppendLine();
        prompt.AppendLine("## Description");
        prompt.AppendLine(smell.Description);
        prompt.AppendLine();

        if (smell.Evidence.Any())
        {
            prompt.AppendLine("## Evidence");
            foreach (var evidence in smell.Evidence)
            {
                prompt.AppendLine($"- {evidence}");
            }
            prompt.AppendLine();
        }

        if (smell.Metrics.Any())
        {
            prompt.AppendLine("## Metrics");
            foreach (var metric in smell.Metrics)
            {
                prompt.AppendLine($"- {metric.Key}: {metric.Value}");
            }
            prompt.AppendLine();
        }

        var componentContext = ExtractComponentContext(smell.AffectedComponentId, analysisResult);
        if (!string.IsNullOrEmpty(componentContext))
        {
            prompt.AppendLine("## Component Context");
            prompt.AppendLine(componentContext);
            prompt.AppendLine();
        }

        prompt.AppendLine("## Task");
        prompt.AppendLine("Please provide:");
        prompt.AppendLine("1. A clear explanation of why this is an architectural problem");
        prompt.AppendLine("2. The potential impact on the system");
        prompt.AppendLine("3. A recommended refactoring approach with specific steps");
        prompt.AppendLine("4. Alternative solutions if applicable");
        prompt.AppendLine("5. If possible, a code example showing the improved design");
        prompt.AppendLine();
        prompt.AppendLine("Focus on practical, actionable advice.");

        return prompt.ToString();
    }

    /// <summary>
    /// Builds a prompt for rule violation explanation
    /// </summary>
    public string BuildRuleViolationPrompt(RuleViolation violation, CodeAnalysisResult analysisResult)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine("You are an expert software architect reviewing architectural compliance.");
        prompt.AppendLine();
        prompt.AppendLine("# Rule Violation Detected");
        prompt.AppendLine();
        prompt.AppendLine($"**Rule ID**: {violation.RuleId}");
        prompt.AppendLine($"**Rule Name**: {violation.RuleName}");
        prompt.AppendLine($"**Severity**: {violation.Severity}");
        prompt.AppendLine($"**Component**: {violation.ViolatingComponentName}");
        prompt.AppendLine($"**Compliance Score**: {violation.ComplianceScore:P0}");
        prompt.AppendLine();
        prompt.AppendLine("## Description");
        prompt.AppendLine(violation.Description);
        prompt.AppendLine();

        if (violation.Evidence.Any())
        {
            prompt.AppendLine("## Evidence");
            foreach (var evidence in violation.Evidence)
            {
                prompt.AppendLine($"- {evidence}");
            }
            prompt.AppendLine();
        }

        prompt.AppendLine("## Task");
        prompt.AppendLine("Please provide:");
        prompt.AppendLine("1. An explanation of the architectural rule and its purpose");
        prompt.AppendLine("2. Why this violation matters for the system");
        prompt.AppendLine("3. Concrete steps to achieve compliance");
        prompt.AppendLine("4. Examples of compliant architectural patterns");
        prompt.AppendLine();
        prompt.AppendLine("Be specific and actionable in your recommendations.");

        return prompt.ToString();
    }

    /// <summary>
    /// Builds a batch prompt for multiple issues
    /// </summary>
    public string BuildBatchPrompt(IReadOnlyList<ArchitectureSmell> smells, IReadOnlyList<RuleViolation> violations, int maxIssues = 5)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine("You are an expert software architect conducting an architecture review.");
        prompt.AppendLine();
        prompt.AppendLine("# Architecture Review Summary");
        prompt.AppendLine();
        prompt.AppendLine($"**Total Smells**: {smells.Count}");
        prompt.AppendLine($"**Total Violations**: {violations.Count}");
        prompt.AppendLine();

        var criticalSmells = smells
            .Where(s => s.Severity >= SeverityLevel.High)
            .OrderByDescending(s => s.Severity)
            .Take(maxIssues)
            .ToList();

        if (criticalSmells.Any())
        {
            prompt.AppendLine("## Critical Architecture Smells");
            prompt.AppendLine();

            foreach (var smell in criticalSmells)
            {
                prompt.AppendLine($"### {smell.Title}");
                prompt.AppendLine($"- **Component**: {smell.AffectedComponentName}");
                prompt.AppendLine($"- **Severity**: {smell.Severity}");
                prompt.AppendLine($"- **Issue**: {smell.Description}");

                if (smell.Evidence.Any())
                {
                    prompt.AppendLine($"- **Key Evidence**: {smell.Evidence.First()}");
                }

                prompt.AppendLine();
            }
        }

        var criticalViolations = violations
            .Where(v => v.Severity >= SeverityLevel.High)
            .OrderByDescending(v => v.Severity)
            .Take(maxIssues)
            .ToList();

        if (criticalViolations.Any())
        {
            prompt.AppendLine("## Critical Rule Violations");
            prompt.AppendLine();

            foreach (var violation in criticalViolations)
            {
                prompt.AppendLine($"### {violation.RuleName}");
                prompt.AppendLine($"- **Component**: {violation.ViolatingComponentName}");
                prompt.AppendLine($"- **Severity**: {violation.Severity}");
                prompt.AppendLine($"- **Issue**: {violation.Description}");
                prompt.AppendLine();
            }
        }

        prompt.AppendLine("## Task");
        prompt.AppendLine("Please provide:");
        prompt.AppendLine("1. An executive summary of the architectural health");
        prompt.AppendLine("2. The top 3 most critical issues to address first");
        prompt.AppendLine("3. A prioritized roadmap for remediation");
        prompt.AppendLine("4. Key architectural improvements that would have the most impact");
        prompt.AppendLine();
        prompt.AppendLine("Focus on strategic, high-level guidance.");

        return prompt.ToString();
    }

    private string ExtractComponentContext(string componentId, CodeAnalysisResult analysisResult)
    {
        var type = analysisResult.Types.FirstOrDefault(t => t.TypeId == componentId);

        if (type == null)
            return string.Empty;

        var context = new StringBuilder();

        context.AppendLine($"**Type**: {type.FullName}");
        context.AppendLine($"**Kind**: {type.Kind}");
        context.AppendLine($"**Layer**: {type.Layer}");
        context.AppendLine($"**Lines of Code**: {type.LineCount}");
        context.AppendLine($"**Complexity**: {type.CyclomaticComplexity}");

        var methods = analysisResult.Methods
            .Where(m => m.TypeId == componentId)
            .Take(5)
            .ToList();

        if (methods.Any())
        {
            context.AppendLine();
            context.AppendLine("**Key Methods**:");
            foreach (var method in methods)
            {
                context.AppendLine($"- {method.Name} (Complexity: {method.CyclomaticComplexity})");
            }
        }

        var dependencies = analysisResult.Dependencies
            .Where(d => d.SourceTypeId == componentId)
            .Take(5)
            .ToList();

        if (dependencies.Any())
        {
            context.AppendLine();
            context.AppendLine($"**Dependencies**: {dependencies.Count} types");
        }

        return context.ToString();
    }
}