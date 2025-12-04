using System.Text.RegularExpressions;
using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using ArchitectureReviewer.Core.Rules;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.Analysis.RuleEngine;

/// <summary>
/// Service for evaluating architecture compliance rules
/// </summary>
public sealed class RuleEngineService : IRuleEngine
{
    private readonly ILogger<RuleEngineService> _logger;
    private readonly RulesConfiguration _config;

    public RuleEngineService(ILogger<RuleEngineService> logger, RulesConfiguration config)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _config = config ?? throw new ArgumentNullException(nameof(config));
    }

    public async Task<IReadOnlyList<RuleViolation>> EvaluateRulesAsync(CodeAnalysisResult analysisResult, DependencyGraph graph, GraphMetrics metrics, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Evaluating architecture compliance rules");

        var violations = new List<RuleViolation>();

        _logger.LogDebug("Evaluating layer rules");
        violations.AddRange(EvaluateLayerRules(analysisResult, graph));

        _logger.LogDebug("Evaluating coupling rules");
        violations.AddRange(EvaluateCouplingRules(metrics));

        _logger.LogDebug("Evaluating naming rules");
        violations.AddRange(EvaluateNamingRules(analysisResult));

        _logger.LogDebug("Evaluating threshold rules");
        violations.AddRange(EvaluateThresholdRules(analysisResult));

        _logger.LogDebug("Evaluating custom rules");
        violations.AddRange(await EvaluateCustomRulesAsync(analysisResult, graph, cancellationToken));

        _logger.LogInformation("Found {Count} rule violations", violations.Count);

        return violations.OrderByDescending(v => v.Severity)
                         .ThenBy(v => v.RuleId)
                         .ToList();
    }

    private List<RuleViolation> EvaluateLayerRules(CodeAnalysisResult analysisResult, DependencyGraph graph)
    {
        var violations = new List<RuleViolation>();

        foreach (var rule in _config.LayerRules)
        {
            var layerTypes = analysisResult.Types.Where(t => MatchesLayerPattern(t.Namespace, rule.NamespacePatterns)).ToList();

            foreach (var type in layerTypes)
            {
                var dependencies = analysisResult.Dependencies.Where(d => d.SourceTypeId == type.TypeId).ToList();

                foreach (var dependency in dependencies)
                {
                    var targetType = analysisResult.Types.FirstOrDefault(t => t.TypeId == dependency.TargetTypeId);
                    if (targetType == null) continue;

                    var targetLayer = InferLayer(targetType.Namespace);

                    var canDependOn = rule.CanDependOn.Contains(targetLayer);
                    var cannotDependOn = rule.CannotDependOn.Contains(targetLayer);

                    if (cannotDependOn || (!canDependOn && rule.CanDependOn.Any()))
                    {
                        var evidence = new List<string>
                        {
                            $"Type in '{rule.LayerName}' layer depends on type in '{targetLayer}' layer",
                            $"Source: {type.FullName}",
                            $"Target: {targetType.FullName}",
                            $"Allowed dependencies: {string.Join(", ", rule.CanDependOn)}"
                        };

                        violations.Add(new RuleViolation
                        {
                            RuleId = rule.RuleId,
                            RuleName = rule.Name,
                            Description = $"Layer dependency rule violated: {rule.LayerName} should not depend on {targetLayer}",
                            Severity = rule.ViolationSeverity,
                            ViolatingComponentId = type.TypeId,
                            ViolatingComponentName = type.FullName,
                            Evidence = evidence,
                            ComplianceScore = 0.0,
                            Location = new Location
                            {
                                FilePath = "",
                                StartLine = 0,
                                EndLine = 0,
                                StartColumn = 0,
                                EndColumn = 0
                            }
                        });
                    }
                }
            }
        }

        return violations;
    }

    private List<RuleViolation> EvaluateCouplingRules(GraphMetrics metrics)
    {
        var violations = new List<RuleViolation>();

        foreach (var rule in _config.CouplingRules)
        {
            foreach (var coupling in metrics.CouplingMetrics.Values)
            {
                var violatesRule = false;
                var evidence = new List<string>();

                if (coupling.FanOut > rule.MaxEfferentCoupling)
                {
                    violatesRule = true;
                    evidence.Add($"Efferent coupling ({coupling.FanOut}) exceeds limit ({rule.MaxEfferentCoupling})");
                }

                if (coupling.FanIn > rule.MaxAfferentCoupling)
                {
                    violatesRule = true;
                    evidence.Add($"Afferent coupling ({coupling.FanIn}) exceeds limit ({rule.MaxAfferentCoupling})");
                }

                if (coupling.Instability > rule.MaxInstability)
                {
                    violatesRule = true;
                    evidence.Add($"Instability ({coupling.Instability:F2}) exceeds limit ({rule.MaxInstability:F2})");
                }

                if (violatesRule)
                {
                    var complianceScore = CalculateCouplingComplianceScore(coupling, rule);

                    violations.Add(new RuleViolation
                    {
                        RuleId = rule.RuleId,
                        RuleName = rule.Name,
                        Description = $"Coupling metrics exceed defined thresholds",
                        Severity = rule.ViolationSeverity,
                        ViolatingComponentId = coupling.NodeId,
                        ViolatingComponentName = coupling.NodeId,
                        Evidence = evidence,
                        ComplianceScore = complianceScore,
                        Location = new Location
                        {
                            FilePath = "",
                            StartLine = 0,
                            EndLine = 0,
                            StartColumn = 0,
                            EndColumn = 0
                        }
                    });
                }
            }
        }

        return violations;
    }

    private List<RuleViolation> EvaluateNamingRules(CodeAnalysisResult analysisResult)
    {
        var violations = new List<RuleViolation>();

        foreach (var rule in _config.NamingRules)
        {
            IEnumerable<(string id, string name, string kind)> targets = rule.Target switch
            {
                "Interface" => analysisResult.Types
                    .Where(t => t.Kind == TypeKind.Interface)
                    .Select(t => (t.TypeId, t.FullName, "Interface")),

                "AsyncMethod" => analysisResult.Methods
                    .Where(m => m.IsAsync)
                    .Select(m => (m.MethodId, m.Name, "AsyncMethod")),

                "TestClass" => analysisResult.Types
                    .Where(t => t.FullName.Contains("Test", StringComparison.OrdinalIgnoreCase))
                    .Select(t => (t.TypeId, t.FullName, "TestClass")),

                _ => Enumerable.Empty<(string, string, string)>()
            };

            foreach (var target in targets)
            {
                bool matches = rule.IsRegex
                    ? Regex.IsMatch(target.name, rule.Pattern)
                    : target.name.Contains(rule.Pattern, StringComparison.OrdinalIgnoreCase);

                if (!matches)
                {
                    var evidence = new List<string>
                    {
                        $"{target.kind} '{target.name}' does not match naming pattern '{rule.Pattern}'",
                        rule.IsRegex ? "Pattern is a regular expression" : "Pattern is case-insensitive substring"
                    };

                    violations.Add(new RuleViolation
                    {
                        RuleId = rule.RuleId,
                        RuleName = rule.Name,
                        Description = $"Naming convention violation for {target.kind}",
                        Severity = rule.ViolationSeverity,
                        ViolatingComponentId = target.id,
                        ViolatingComponentName = target.name,
                        Evidence = evidence,
                        ComplianceScore = 0.0,
                        Location = new Location
                        {
                            FilePath = "",
                            StartLine = 0,
                            EndLine = 0,
                            StartColumn = 0,
                            EndColumn = 0
                        }
                    });
                }
            }
        }

        return violations;
    }

    private List<RuleViolation> EvaluateThresholdRules(CodeAnalysisResult analysisResult)
    {
        var violations = new List<RuleViolation>();
        var thresholds = _config.Thresholds;

        foreach (var type in analysisResult.Types.Where(t => t.Kind == TypeKind.Class))
        {
            if (type.CyclomaticComplexity > thresholds.MaxCyclomaticComplexity)
            {
                violations.Add(CreateThresholdViolation(
                    "THR001",
                    "Maximum Cyclomatic Complexity",
                    type.TypeId,
                    type.FullName,
                    $"Complexity ({type.CyclomaticComplexity}) exceeds threshold ({thresholds.MaxCyclomaticComplexity})",
                    type.CyclomaticComplexity,
                    thresholds.MaxCyclomaticComplexity,
                    SeverityLevel.High));
            }

            if (type.LineCount > thresholds.MaxClassLength)
            {
                violations.Add(CreateThresholdViolation(
                    "THR002",
                    "Maximum Class Length",
                    type.TypeId,
                    type.FullName,
                    $"Line count ({type.LineCount}) exceeds threshold ({thresholds.MaxClassLength})",
                    type.LineCount,
                    thresholds.MaxClassLength,
                    SeverityLevel.Medium));
            }
        }

        foreach (var method in analysisResult.Methods)
        {
            if (method.LineCount > thresholds.MaxMethodLength)
            {
                violations.Add(CreateThresholdViolation(
                    "THR003",
                    "Maximum Method Length",
                    method.MethodId,
                    method.Name,
                    $"Method length ({method.LineCount}) exceeds threshold ({thresholds.MaxMethodLength})",
                    method.LineCount,
                    thresholds.MaxMethodLength,
                    SeverityLevel.Medium));
            }

            if (method.ParameterCount > thresholds.MaxParameterCount)
            {
                violations.Add(CreateThresholdViolation(
                    "THR004",
                    "Maximum Parameter Count",
                    method.MethodId,
                    method.Name,
                    $"Parameter count ({method.ParameterCount}) exceeds threshold ({thresholds.MaxParameterCount})",
                    method.ParameterCount,
                    thresholds.MaxParameterCount,
                    SeverityLevel.Low));
            }
        }

        return violations;
    }

    private Task<List<RuleViolation>> EvaluateCustomRulesAsync(CodeAnalysisResult analysisResult, DependencyGraph graph, CancellationToken cancellationToken)
    {
        var violations = new List<RuleViolation>();

        foreach (var rule in _config.CustomRules)
        {
            try
            {
                var ruleViolations = EvaluateCustomRule(rule, analysisResult, graph);
                violations.AddRange(ruleViolations);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to evaluate custom rule: {RuleId}", rule.RuleId);
            }
        }

        return Task.FromResult(violations);
    }

    private List<RuleViolation> EvaluateCustomRule(CustomRule rule, CodeAnalysisResult analysisResult, DependencyGraph graph)
    {
        return new List<RuleViolation>();
    }

    private RuleViolation CreateThresholdViolation(
        string ruleId,
        string ruleName,
        string componentId,
        string componentName,
        string description,
        int actualValue,
        int threshold,
        SeverityLevel severity)
    {
        var complianceScore = Math.Max(0, 1.0 - ((actualValue - threshold) / (double)threshold));

        return new RuleViolation
        {
            RuleId = ruleId,
            RuleName = ruleName,
            Description = description,
            Severity = severity,
            ViolatingComponentId = componentId,
            ViolatingComponentName = componentName,
            Evidence = new[] { description },
            ComplianceScore = complianceScore,
            Location = new Location
            {
                FilePath = "",
                StartLine = 0,
                EndLine = 0,
                StartColumn = 0,
                EndColumn = 0
            }
        };
    }

    private double CalculateCouplingComplianceScore(CouplingMetrics coupling, CouplingRule rule)
    {
        var scores = new List<double>();

        if (rule.MaxEfferentCoupling < int.MaxValue)
        {
            var score = Math.Max(0, 1.0 - ((coupling.FanOut - rule.MaxEfferentCoupling) / (double)rule.MaxEfferentCoupling));
            scores.Add(score);
        }

        if (rule.MaxAfferentCoupling < int.MaxValue)
        {
            var score = Math.Max(0, 1.0 - ((coupling.FanIn - rule.MaxAfferentCoupling) / (double)rule.MaxAfferentCoupling));
            scores.Add(score);
        }

        if (rule.MaxInstability < 1.0)
        {
            var score = Math.Max(0, 1.0 - ((coupling.Instability - rule.MaxInstability) / rule.MaxInstability));
            scores.Add(score);
        }

        return scores.Any() ? scores.Average() : 1.0;
    }

    private bool MatchesLayerPattern(string namespaceName, IReadOnlyList<string> patterns)
    {
        foreach (var pattern in patterns)
        {
            var regexPattern = "^" + Regex.Escape(pattern).Replace("\\*", ".*") + "$";
            if (Regex.IsMatch(namespaceName, regexPattern, RegexOptions.IgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private string InferLayer(string namespaceName)
    {
        var lower = namespaceName.ToLowerInvariant();

        if (lower.Contains("domain")) return "Domain";
        if (lower.Contains("application") || lower.Contains("service")) return "Application";
        if (lower.Contains("infrastructure") || lower.Contains("data") || lower.Contains("persistence"))
            return "Infrastructure";
        if (lower.Contains("presentation") || lower.Contains("api") || lower.Contains("web") ||
            lower.Contains("ui") || lower.Contains("controllers"))
            return "Presentation";

        return "Unknown";
    }
}