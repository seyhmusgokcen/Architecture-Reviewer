using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using ArchitectureReviewer.LLM.DiffGeneration;
using ArchitectureReviewer.LLM.Privacy;
using ArchitectureReviewer.LLM.PromptBuilding;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.LLM;

/// <summary>
/// Main service for generating LLM-based architectural suggestions
/// </summary>
public sealed class LLMSuggestionService : ILLMSuggestionService
{
    private readonly ILogger<LLMSuggestionService> _logger;
    private readonly LLMConfiguration _config;
    private readonly PromptBuilder _promptBuilder;
    private readonly PIIMasker _piiMasker;
    private readonly TokenBudgetManager _tokenBudget;
    private readonly MockLLMService _mockLLM;
    private readonly UnifiedDiffGenerator _diffGenerator;

    public LLMSuggestionService(
        ILogger<LLMSuggestionService> logger,
        LLMConfiguration config,
        PromptBuilder promptBuilder,
        PIIMasker piiMasker,
        TokenBudgetManager tokenBudget,
        MockLLMService mockLLM,
        UnifiedDiffGenerator diffGenerator)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _promptBuilder = promptBuilder ?? throw new ArgumentNullException(nameof(promptBuilder));
        _piiMasker = piiMasker ?? throw new ArgumentNullException(nameof(piiMasker));
        _tokenBudget = tokenBudget ?? throw new ArgumentNullException(nameof(tokenBudget));
        _mockLLM = mockLLM ?? throw new ArgumentNullException(nameof(mockLLM));
        _diffGenerator = diffGenerator ?? throw new ArgumentNullException(nameof(diffGenerator));
    }

    public async Task<IReadOnlyList<ArchitectureSuggestion>> GenerateSuggestionsAsync(
        IReadOnlyList<ArchitectureSmell> smells,
        IReadOnlyList<RuleViolation> violations,
        CodeAnalysisResult analysisResult,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Generating suggestions for {SmellCount} smells and {ViolationCount} violations",
            smells.Count, violations.Count);

        var suggestions = new List<ArchitectureSuggestion>();

        var prioritizedSmells = smells
            .Where(s => s.Severity >= SeverityLevel.Medium)
            .OrderByDescending(s => s.Severity)
            .Take(10)
            .ToList();

        foreach (var smell in prioritizedSmells)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            try
            {
                var suggestion = await GenerateSuggestionForSmellAsync(
                    smell, analysisResult, cancellationToken);

                suggestions.Add(suggestion);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to generate suggestion for smell {SmellId}", smell.SmellId);
            }
        }

        var prioritizedViolations = violations
            .Where(v => v.Severity >= SeverityLevel.Medium)
            .OrderByDescending(v => v.Severity)
            .Take(5)
            .ToList();

        foreach (var violation in prioritizedViolations)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            try
            {
                var suggestion = await GenerateSuggestionForViolationAsync(
                    violation, analysisResult, cancellationToken);

                suggestions.Add(suggestion);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to generate suggestion for violation {RuleId}", violation.RuleId);
            }
        }

        _logger.LogInformation("Generated {Count} architectural suggestions", suggestions.Count);

        return suggestions;
    }

    private async Task<ArchitectureSuggestion> GenerateSuggestionForSmellAsync(ArchitectureSmell smell, CodeAnalysisResult analysisResult, CancellationToken cancellationToken)
    {
        var prompt = _promptBuilder.BuildSmellRemediationPrompt(smell, analysisResult);

        prompt = _piiMasker.MaskPII(prompt);

        if (!_tokenBudget.IsWithinBudget(prompt))
        {
            prompt = _tokenBudget.TruncateToFit(prompt);
        }

        var explanation = await _mockLLM.GenerateSuggestionAsync(smell, analysisResult, cancellationToken);

        var diff = _diffGenerator.GenerateDiff(smell, explanation);

        var confidence = CalculateConfidence(smell);

        var alternatives = GenerateAlternatives(smell);

        return new ArchitectureSuggestion
        {
            SuggestionId = Guid.NewGuid().ToString(),
            RelatedSmellId = smell.SmellId,
            Title = $"Refactor {smell.AffectedComponentName} to address {smell.Type}",
            Explanation = explanation,
            ProposedSolution = ExtractProposedSolution(explanation),
            UnifiedDiffPatch = diff,
            Evidence = smell.Evidence,
            ConfidenceScore = confidence,
            AlternativeApproaches = alternatives
        };
    }

    private async Task<ArchitectureSuggestion> GenerateSuggestionForViolationAsync(RuleViolation violation, CodeAnalysisResult analysisResult, CancellationToken cancellationToken)
    {
        var prompt = _promptBuilder.BuildRuleViolationPrompt(violation, analysisResult);

        prompt = _piiMasker.MaskPII(prompt);

        if (!_tokenBudget.IsWithinBudget(prompt))
        {
            prompt = _tokenBudget.TruncateToFit(prompt);
        }

        var explanation = await _mockLLM.GenerateExplanationAsync(
            violation, analysisResult, cancellationToken);

        var confidence = CalculateViolationConfidence(violation);

        return new ArchitectureSuggestion
        {
            SuggestionId = Guid.NewGuid().ToString(),
            RelatedSmellId = violation.RuleId,
            Title = $"Achieve compliance with {violation.RuleName}",
            Explanation = explanation,
            ProposedSolution = ExtractProposedSolution(explanation),
            UnifiedDiffPatch = null,
            Evidence = violation.Evidence,
            ConfidenceScore = confidence,
            AlternativeApproaches = new List<string>
            {
                "Consult with team architect for context-specific guidance",
                "Review similar components that already comply with this rule",
                "Consider architectural patterns that naturally support this rule"
            }
        };
    }

    private double CalculateConfidence(ArchitectureSmell smell)
    {
        var baseConfidence = smell.Severity switch
        {
            SeverityLevel.Critical => 0.95,
            SeverityLevel.High => 0.85,
            SeverityLevel.Medium => 0.75,
            _ => 0.65
        };

        var evidenceBoost = Math.Min(0.1, smell.Evidence.Count * 0.02);
        var metricsBoost = Math.Min(0.05, smell.Metrics.Count * 0.01);

        return Math.Min(1.0, baseConfidence + evidenceBoost + metricsBoost);
    }

    private double CalculateViolationConfidence(RuleViolation violation)
    {
        var baseConfidence = 0.8;

        var complianceAdjustment = (1.0 - violation.ComplianceScore) * 0.15;

        return Math.Min(1.0, baseConfidence + complianceAdjustment);
    }

    private string ExtractProposedSolution(string explanation)
    {
        var lines = explanation.Split('\n');

        var solutionStart = -1;
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Contains("Recommended Refactoring", StringComparison.OrdinalIgnoreCase) ||
                lines[i].Contains("Steps to Achieve", StringComparison.OrdinalIgnoreCase))
            {
                solutionStart = i;
                break;
            }
        }

        if (solutionStart >= 0 && solutionStart < lines.Length - 1)
        {
            return string.Join('\n', lines.Skip(solutionStart + 1).Take(10));
        }

        return "Apply standard refactoring patterns to address the identified issue.";
    }

    private List<string> GenerateAlternatives(ArchitectureSmell smell)
    {
        return smell.Type switch
        {
            SmellType.GodClass => new List<string>
            {
                "Extract classes based on functional cohesion",
                "Apply Domain-Driven Design tactical patterns",
                "Use the Facade pattern to simplify the interface"
            },

            SmellType.TightCoupling => new List<string>
            {
                "Introduce interfaces and dependency injection",
                "Apply the Adapter pattern",
                "Use event-driven architecture for loose coupling"
            },

            SmellType.CyclicDependency => new List<string>
            {
                "Extract shared abstractions",
                "Use the Mediator pattern",
                "Introduce an event bus for decoupling"
            },

            _ => new List<string>
            {
                "Consult established design patterns",
                "Review industry best practices",
                "Consider domain-specific solutions"
            }
        };
    }
}