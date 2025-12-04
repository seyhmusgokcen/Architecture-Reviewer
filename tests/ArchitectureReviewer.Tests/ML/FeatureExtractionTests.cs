using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using ArchitectureReviewer.ML.FeatureExtraction;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ArchitectureReviewer.Tests.ML;

public class FeatureExtractionTests
{
    [Fact]
    public void ExtractFeatures_ShouldGenerate50PlusFeatures()
    {
        // Arrange
        var extractor = new ArchitectureFeatureExtractor(NullLogger<ArchitectureFeatureExtractor>.Instance);
        var context = CreateTestContext();

        // Act
        var featureSets = extractor.ExtractFeatures(
            context.analysisResult,
            context.graph,
            context.metrics);

        // Assert
        featureSets.Should().NotBeEmpty();
        featureSets.First().Features.Should().HaveCountGreaterOrEqualTo(50);
    }

    [Fact]
    public void ExtractFeatures_ShouldIncludeCodeMetrics()
    {
        // Arrange
        var extractor = new ArchitectureFeatureExtractor(NullLogger<ArchitectureFeatureExtractor>.Instance);
        var context = CreateTestContext();

        // Act
        var featureSets = extractor.ExtractFeatures(
            context.analysisResult,
            context.graph,
            context.metrics);

        // Assert
        var features = featureSets.First().Features;
        features.Should().ContainKey("LineCount");
        features.Should().ContainKey("CyclomaticComplexity");
        features.Should().ContainKey("MethodCount");
        features.Should().ContainKey("PropertyCount");
    }

    [Fact]
    public void ExtractFeatures_ShouldIncludeGraphMetrics()
    {
        // Arrange
        var extractor = new ArchitectureFeatureExtractor(NullLogger<ArchitectureFeatureExtractor>.Instance);
        var context = CreateTestContext();

        // Act
        var featureSets = extractor.ExtractFeatures(
            context.analysisResult,
            context.graph,
            context.metrics);

        // Assert
        var features = featureSets.First().Features;
        features.Should().ContainKey("FanIn");
        features.Should().ContainKey("FanOut");
        features.Should().ContainKey("PageRank");
        features.Should().ContainKey("BetweennessCentrality");
    }

    private (CodeAnalysisResult analysisResult, DependencyGraph graph, GraphMetrics metrics) CreateTestContext()
    {
        var type = new TypeInfo
        {
            TypeId = "TestType",
            FullName = "Test.TestType",
            Namespace = "Test",
            ProjectId = "TestProject",
            Kind = TypeKind.Class,
            Accessibility = AccessModifier.Public,
            IsAbstract = false,
            IsSealed = false,
            IsStatic = false,
            IsGeneric = false,
            GenericParameters = Array.Empty<string>(),
            Interfaces = Array.Empty<string>(),
            BaseType = null,
            Attributes = Array.Empty<AttributeInfo>(),
            LineCount = 100,
            CyclomaticComplexity = 10,
            Layer = "Domain"
        };

        var analysisResult = new CodeAnalysisResult
        {
            Types = new[] { type },
            Methods = Array.Empty<MethodInfo>(),
            Properties = Array.Empty<PropertyInfo>(),
            Invocations = Array.Empty<InvocationInfo>(),
            InheritanceRelations = Array.Empty<InheritanceRelation>(),
            Dependencies = Array.Empty<DependencyRelation>(),
            SemanticContexts = new Dictionary<string, SemanticContext>()
        };

        var graph = new DependencyGraph
        {
            Nodes = Array.Empty<GraphNode>(),
            Edges = Array.Empty<GraphEdge>(),
            NodeIndex = new Dictionary<string, GraphNode>()
        };

        var metrics = new GraphMetrics
        {
            NodeCount = 1,
            EdgeCount = 0,
            Density = 0,
            StronglyConnectedComponents = Array.Empty<StronglyConnectedComponent>(),
            Cycles = Array.Empty<DependencyCycle>(),
            PageRankScores = new Dictionary<string, double> { ["TestType"] = 0.5 },
            BetweennessCentrality = new Dictionary<string, double> { ["TestType"] = 0.3 },
            ClosenessCentrality = new Dictionary<string, double>(),
            CouplingMetrics = new Dictionary<string, CouplingMetrics>
            {
                ["TestType"] = new CouplingMetrics
                {
                    NodeId = "TestType",
                    FanIn = 2,
                    FanOut = 3,
                    Instability = 0.6,
                    Abstractness = 0.0,
                    DistanceFromMainSequence = 0.4
                }
            },
            Communities = Array.Empty<Community>(),
            ArchitectureEntropy = 1.0,
            Hotspots = Array.Empty<ArchitectureHotspot>()
        };

        return (analysisResult, graph, metrics);
    }
}