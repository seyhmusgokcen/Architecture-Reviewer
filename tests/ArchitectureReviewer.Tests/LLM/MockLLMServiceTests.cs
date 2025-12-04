using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using ArchitectureReviewer.LLM;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class MockLLMServiceTests
{
    [Fact]
    public async Task GenerateSuggestionAsync_ShouldReturnSuggestion()
    {
        // Arrange
        var config = CreateConfig();
        var service = new MockLLMService(NullLogger<MockLLMService>.Instance, config);
        var smell = CreateTestSmell();
        var analysisResult = CreateEmptyAnalysisResult();

        // Act
        var suggestion = await service.GenerateSuggestionAsync(smell, analysisResult, default);

        // Assert
        suggestion.Should().NotBeNullOrEmpty();
        suggestion.Should().Contain("Analysis");
    }

    [Fact]
    public async Task GenerateExplanationAsync_ShouldReturnExplanation()
    {
        // Arrange
        var config = CreateConfig();
        var service = new MockLLMService(NullLogger<MockLLMService>.Instance, config);
        var violation = CreateTestViolation();
        var analysisResult = CreateEmptyAnalysisResult();

        // Act
        var explanation = await service.GenerateExplanationAsync(violation, analysisResult, default);

        // Assert
        explanation.Should().NotBeNullOrEmpty();
        explanation.Should().Contain("Understanding");
    }

    private LLMConfiguration CreateConfig()
    {
        return new LLMConfiguration
        {
            MockMode = true,
            MaxTokens = 2000,
            Temperature = 0.7,
            MaxRetries = 3,
            RetryDelayMs = 1000,
            TimeoutSeconds = 30,
            EnablePIIMasking = true,
            PIIPatterns = Array.Empty<string>()
        };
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
            Evidence = new[] { "Evidence 1" },
            Metrics = new Dictionary<string, object>(),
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