using System.Text;
using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;

namespace ArchitectureReviewer.LLM;

/// <summary>
/// Mock LLM service that generates suggestions based on rules (no external API calls)
/// </summary>
public sealed class MockLLMService
{
    private readonly ILogger<MockLLMService> _logger;
    private readonly LLMConfiguration _config;
    private readonly AsyncRetryPolicy _retryPolicy;

    public MockLLMService(ILogger<MockLLMService> logger, LLMConfiguration config)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _config = config ?? throw new ArgumentNullException(nameof(config));

        _retryPolicy = Policy
            .Handle<Exception>()
            .WaitAndRetryAsync(
                retryCount: _config.MaxRetries,
                sleepDurationProvider: attempt => TimeSpan.FromMilliseconds(_config.RetryDelayMs * attempt),
                onRetry: (exception, timeSpan, attempt, context) =>
                {
                    _logger.LogWarning(
                        "Retry attempt {Attempt} after {Delay}ms due to: {Error}",
                        attempt, timeSpan.TotalMilliseconds, exception.Message);
                });
    }

    /// <summary>
    /// Generates a suggestion for an architecture smell (mock mode)
    /// </summary>
    public async Task<string> GenerateSuggestionAsync(ArchitectureSmell smell, CodeAnalysisResult analysisResult, CancellationToken cancellationToken = default)
    {
        return await _retryPolicy.ExecuteAsync(async () =>
        {
            await Task.Delay(50, cancellationToken);

            return GenerateSmellSuggestion(smell);
        });
    }

    /// <summary>
    /// Generates an explanation for a rule violation (mock mode)
    /// </summary>
    public async Task<string> GenerateExplanationAsync(RuleViolation violation, CodeAnalysisResult analysisResult, CancellationToken cancellationToken = default)
    {
        return await _retryPolicy.ExecuteAsync(async () =>
        {
            await Task.Delay(50, cancellationToken);

            return GenerateViolationExplanation(violation);
        });
    }

    private string GenerateSmellSuggestion(ArchitectureSmell smell)
    {
        var suggestion = new StringBuilder();

        suggestion.AppendLine($"## Analysis of {smell.Title}");
        suggestion.AppendLine();

        suggestion.AppendLine("### Problem Explanation");
        suggestion.AppendLine(GetSmellExplanation(smell.Type));
        suggestion.AppendLine();

        suggestion.AppendLine("### Impact on System");
        suggestion.AppendLine(GetSmellImpact(smell.Type, smell.Severity));
        suggestion.AppendLine();

        suggestion.AppendLine("### Recommended Refactoring");
        suggestion.AppendLine(GetSmellRefactoring(smell.Type));
        suggestion.AppendLine();

        suggestion.AppendLine("### Implementation Steps");
        var steps = GetRefactoringSteps(smell.Type);
        for (int i = 0; i < steps.Count; i++)
        {
            suggestion.AppendLine($"{i + 1}. {steps[i]}");
        }
        suggestion.AppendLine();

        suggestion.AppendLine("### Alternative Approaches");
        suggestion.AppendLine(GetAlternativeApproaches(smell.Type));

        return suggestion.ToString();
    }

    private string GenerateViolationExplanation(RuleViolation violation)
    {
        var explanation = new StringBuilder();

        explanation.AppendLine($"## Understanding {violation.RuleName}");
        explanation.AppendLine();

        explanation.AppendLine("### Rule Purpose");
        explanation.AppendLine(GetRulePurpose(violation.RuleId));
        explanation.AppendLine();

        explanation.AppendLine("### Why This Matters");
        explanation.AppendLine(GetViolationImpact(violation.Severity));
        explanation.AppendLine();

        explanation.AppendLine("### Steps to Achieve Compliance");
        var steps = GetComplianceSteps(violation.RuleId);
        for (int i = 0; i < steps.Count; i++)
        {
            explanation.AppendLine($"{i + 1}. {steps[i]}");
        }
        explanation.AppendLine();

        explanation.AppendLine("### Compliant Pattern Examples");
        explanation.AppendLine(GetCompliantPatterns(violation.RuleId));

        return explanation.ToString();
    }

    private string GetSmellExplanation(SmellType type)
    {
        return type switch
        {
            SmellType.GodClass => "A God Class is a class that knows too much or does too much. It centralizes the intelligence of the system, making it difficult to understand, maintain, and test. This violates the Single Responsibility Principle and creates a bottleneck for changes.",

            SmellType.CyclicDependency => "Cyclic dependencies create tight coupling between components, making them difficult to modify independently. This increases the risk of cascading changes and makes the codebase harder to understand and test in isolation.",

            SmellType.TightCoupling => "Tight coupling occurs when classes have excessive dependencies on concrete implementations rather than abstractions. This makes the code rigid, difficult to test, and resistant to change.",

            SmellType.AnemicDomainModel => "An Anemic Domain Model is characterized by domain objects that contain little or no business logic, with behavior residing in service layers instead. This leads to a procedural style that doesn't leverage the benefits of object-oriented design.",

            SmellType.LayerInversion => "Layer inversion occurs when a lower architectural layer depends on a higher layer, violating the dependency rule. This creates architectural instability and makes the system difficult to evolve.",

            SmellType.SingleResponsibilityViolation => "This class appears to have multiple reasons to change, violating the Single Responsibility Principle. Each class should have only one reason to change, focusing on a single, well-defined responsibility.",

            _ => $"The {type} pattern indicates a design issue that can lead to maintenance problems, reduced code quality, and increased technical debt over time."
        };
    }

    private string GetSmellImpact(SmellType type, SeverityLevel severity)
    {
        var baseImpact = type switch
        {
            SmellType.GodClass => "This centralization creates a single point of failure and makes parallel development difficult. Changes to the class require extensive testing and often break multiple features.",

            SmellType.CyclicDependency => "Cycles make it impossible to understand components in isolation, complicate refactoring efforts, and can lead to initialization order problems at runtime.",

            SmellType.TightCoupling => "High coupling increases the cost of change, makes unit testing difficult, and reduces the ability to reuse components in different contexts.",

            SmellType.AnemicDomainModel => "This pattern leads to scattered business logic across service layers, making domain rules harder to find, understand, and maintain consistently.",

            _ => "This issue can lead to increased maintenance costs, higher bug rates, and reduced developer productivity over time."
        };

        var severityAddendum = severity >= SeverityLevel.High
            ? " Given the high severity, this issue should be prioritized for immediate remediation."
            : "";

        return baseImpact + severityAddendum;
    }

    private string GetSmellRefactoring(SmellType type)
    {
        return type switch
        {
            SmellType.GodClass => "Extract smaller, focused classes following the Single Responsibility Principle. Identify cohesive groups of methods and data that belong together, then extract them into separate classes with clear responsibilities.",

            SmellType.CyclicDependency => "Break the cycle by introducing an abstraction layer or inverting one of the dependencies. Consider using the Dependency Inversion Principle to depend on interfaces rather than concrete types.",

            SmellType.TightCoupling => "Introduce interfaces to decouple concrete implementations. Apply dependency injection to allow flexibility in providing implementations. Use the Strategy or Factory patterns where appropriate.",

            SmellType.AnemicDomainModel => "Move business logic into domain objects as methods that operate on the object's data. Ensure domain objects enforce their own invariants and business rules. Keep services thin, focusing on orchestration.",

            SmellType.LayerInversion => "Introduce an abstraction in the lower layer that the higher layer can implement. Use the Dependency Inversion Principle to ensure dependencies point in the correct direction.",

            _ => "Refactor the code to follow established design principles and patterns. Consider the SOLID principles and ensure proper separation of concerns."
        };
    }

    private List<string> GetRefactoringSteps(SmellType type)
    {
        return type switch
        {
            SmellType.GodClass => new List<string>
            {
                "Identify cohesive groups of related methods and fields",
                "Extract each group into a new class with a clear single responsibility",
                "Update the original class to delegate to the new classes",
                "Ensure proper encapsulation and information hiding",
                "Write comprehensive tests for the new classes",
                "Gradually migrate callers to use the new classes directly where appropriate"
            },

            SmellType.CyclicDependency => new List<string>
            {
                "Visualize the dependency cycle to understand the relationships",
                "Identify the weakest link in the cycle (smallest coupling)",
                "Extract an interface or abstract base class to break the dependency",
                "Apply Dependency Inversion to have classes depend on the abstraction",
                "Verify the cycle is broken using dependency analysis tools",
                "Ensure no new cycles are introduced"
            },

            SmellType.AnemicDomainModel => new List<string>
            {
                "Identify business logic currently in service layers",
                "Move validation and business rules into domain objects as methods",
                "Ensure domain objects protect their invariants through encapsulation",
                "Make constructors enforce required constraints",
                "Keep services focused on orchestration and infrastructure concerns",
                "Add domain events if needed for cross-aggregate communication"
            },

            _ => new List<string>
            {
                "Analyze the current implementation and identify the core issue",
                "Design a solution following established architectural principles",
                "Create necessary abstractions or new classes",
                "Refactor incrementally with tests to ensure correctness",
                "Review the changes with team members",
                "Document the new design for future reference"
            }
        };
    }

    private string GetAlternativeApproaches(SmellType type)
    {
        return type switch
        {
            SmellType.GodClass => "Alternative: Use the Facade pattern to maintain a simpler interface while delegating to specialized classes. Or consider applying Domain-Driven Design tactical patterns like Aggregates and Entities.",

            SmellType.CyclicDependency => "Alternative: Introduce an Event-Driven Architecture where components communicate through events rather than direct dependencies. Or use a Mediator pattern to coordinate interactions.",

            SmellType.TightCoupling => "Alternative: Implement the Adapter pattern to isolate dependencies. Or use the Ports and Adapters (Hexagonal) architecture to keep the core domain isolated from external concerns.",

            _ => "Consider consulting with senior architects or conducting a design review session to explore creative solutions specific to your context."
        };
    }

    private string GetRulePurpose(string ruleId)
    {
        if (ruleId.StartsWith("LR"))
            return "Layer rules ensure proper separation of concerns and maintain the dependency direction in layered architectures. This prevents infrastructure details from leaking into business logic.";

        if (ruleId.StartsWith("CR"))
            return "Coupling rules limit the number of dependencies to keep components loosely coupled and independently changeable. This promotes modularity and testability.";

        if (ruleId.StartsWith("NR"))
            return "Naming rules ensure consistency and clarity in the codebase. Consistent naming makes code more readable and helps developers understand the system's structure quickly.";

        return "This rule enforces architectural best practices that have been proven to improve code quality and maintainability over time.";
    }

    private string GetViolationImpact(SeverityLevel severity)
    {
        return severity switch
        {
            SeverityLevel.Critical => "This violation has severe implications for system stability, security, or maintainability. It should be addressed immediately as it poses significant risks.",
            SeverityLevel.High => "This violation significantly impacts code quality and will make future changes more difficult and error-prone. It should be prioritized for remediation.",
            SeverityLevel.Medium => "This violation contributes to technical debt and will gradually make the codebase harder to work with. Address it when refactoring the affected area.",
            _ => "While not immediately critical, addressing this violation will improve overall code quality and reduce future maintenance burden."
        };
    }

    private List<string> GetComplianceSteps(string ruleId)
    {
        if (ruleId.StartsWith("LR"))
        {
            return new List<string>
            {
                "Identify the incorrect dependency direction",
                "Create interfaces in the lower layer for higher layers to implement",
                "Apply Dependency Inversion Principle",
                "Update dependency injection configuration",
                "Verify the layer structure with architecture tests"
            };
        }

        return new List<string>
        {
            "Review the specific rule requirements and thresholds",
            "Analyze the current code against the rule criteria",
            "Refactor to meet the rule requirements",
            "Add tests to prevent regression",
            "Document the changes for team awareness"
        };
    }

    private string GetCompliantPatterns(string ruleId)
    {
        if (ruleId.StartsWith("LR"))
        {
            return "Clean Architecture and Onion Architecture are examples of compliant patterns. In these patterns, the domain layer has no dependencies, application layer depends only on domain, and infrastructure depends on both but is injected from the outside.";
        }

        return "Follow established design patterns like Repository, Service Layer, and Dependency Injection to maintain proper separation of concerns and adhere to architectural rules.";
    }
}