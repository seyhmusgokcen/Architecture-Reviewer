using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using ArchitectureReviewer.LLM.PromptBuilding;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class PromptBuilderTests
{
    [Fact]
    public void BuildSmellRemediationPrompt_ShouldIncludeAllSections()
    {
        // Arrange
        var builder = new PromptBuilder(NullLogger<PromptBuilder>.Instance);
        var smell = CreateTestSmell();
        var analysisResult = CreateEmptyAnalysisResult();

        // Act
        var prompt = builder.BuildSmellRemediationPrompt(smell, analysisResult);

        // Assert
        prompt.Should().Contain("Architecture Issue Detected");
        prompt.Should().Contain(smell.Type.ToString());
        prompt.Should().Contain(smell.Description);
        prompt.Should().Contain("Evidence");
        prompt.Should().Contain("Task");
    }

    [Fact]
    public void BuildRuleViolationPrompt_ShouldIncludeRuleDetails()
    {
        // Arrange
        var builder = new PromptBuilder(NullLogger<PromptBuilder>.Instance);
        var violation = CreateTestViolation();
        var analysisResult = CreateEmptyAnalysisResult();

        // Act
        var prompt = builder.BuildRuleViolationPrompt(violation, analysisResult);

        // Assert
        prompt.Should().Contain("Rule Violation Detected");
        prompt.Should().Contain(violation.RuleName);
        prompt.Should().Contain(violation.Description);
    }

    private ArchitectureSmell CreateTestSmell()
    {
        return new ArchitectureSmell
        {
            SmellId = "smell1",
            Type = SmellType.GodClass,
            Title = "God Class",
            Description = "Test description",
            Severity = SeverityLevel.High,
            AffectedComponentId = "TestComponent",
            AffectedComponentName = "Test.TestComponent",
            Evidence = new[] { "Evidence 1", "Evidence 2" },
            Metrics = new Dictionary<string, object>
            {
                ["LineCount"] = 500,
                ["Complexity"] = 50
            },
            Location = new Location
            {
                FilePath = "test.cs",
                StartLine = 1,
                EndLine = 10,
                StartColumn = 0,
                EndColumn = 0
            }
        };
    }

    private RuleViolation CreateTestViolation()
    {
        return new RuleViolation
        {
            RuleId = "LR001",
            RuleName = "Test Rule",
            Description = "Test violation",
            Severity = SeverityLevel.High,
            ViolatingComponentId = "TestComponent",
            ViolatingComponentName = "Test.TestComponent",
            Evidence = new[] { "Evidence 1" },
            ComplianceScore = 0.5,
            Location = new Location
            {
                FilePath = "test.cs",
                StartLine = 1,
                EndLine = 10,
                StartColumn = 0,
                EndColumn = 0
            }
        };
    }

    private CodeAnalysisResult CreateEmptyAnalysisResult()
    {
        return new CodeAnalysisResult
        {
            Types = Array.Empty<TypeInfo>(),
            Methods = Array.Empty<MethodInfo>(),
            Properties = Array.Empty<PropertyInfo>(),
            Invocations = Array.Empty<InvocationInfo>(),
            InheritanceRelations = Array.Empty<InheritanceRelation>(),
            Dependencies = Array.Empty<DependencyRelation>(),
            SemanticContexts = new Dictionary<string, SemanticContext>()
        };
    }
}