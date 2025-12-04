using ArchitectureReviewer.Analysis.SmellDetection;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using FluentAssertions;
using Xunit;

public class CyclicDependencyDetectorTests
{
    [Fact]
    public void Detect_WithCycles_ShouldIdentify()
    {
        // Arrange
        var context = CreateContextWithCycles();
        var detector = new CyclicDependencyDetector();

        // Act
        var smells = detector.Detect(context);

        // Assert
        smells.Should().NotBeEmpty();
        smells.Should().AllSatisfy(s => s.Type.Should().Be(SmellType.CyclicDependency));
    }

    [Fact]
    public void Detect_WithNoCycles_ShouldNotDetect()
    {
        // Arrange
        var context = CreateContextWithoutCycles();
        var detector = new CyclicDependencyDetector();

        // Act
        var smells = detector.Detect(context);

        // Assert
        smells.Should().BeEmpty();
    }

    private SmellDetectionContext CreateContextWithCycles()
    {
        var nodes = new[]
        {
            CreateNode("A"),
            CreateNode("B"),
            CreateNode("C")
        };

        var graph = new DependencyGraph
        {
            Nodes = nodes,
            Edges = Array.Empty<GraphEdge>(),
            NodeIndex = nodes.ToDictionary(n => n.Id)
        };

        var cycles = new[]
        {
            new DependencyCycle
            {
                Path = new[] { "A", "B", "C", "A" },
                Depth = 3,
                Severity = 30.0
            }
        };

        var metrics = new GraphMetrics
        {
            NodeCount = nodes.Length,
            EdgeCount = 0,
            Density = 0,
            StronglyConnectedComponents = Array.Empty<StronglyConnectedComponent>(),
            Cycles = cycles,
            PageRankScores = new Dictionary<string, double>(),
            BetweennessCentrality = new Dictionary<string, double>(),
            ClosenessCentrality = new Dictionary<string, double>(),
            CouplingMetrics = new Dictionary<string, CouplingMetrics>(),
            Communities = Array.Empty<Community>(),
            ArchitectureEntropy = 0,
            Hotspots = Array.Empty<ArchitectureHotspot>()
        };

        return new SmellDetectionContext
        {
            AnalysisResult = CreateEmptyAnalysisResult(),
            Graph = graph,
            Metrics = metrics
        };
    }

    private SmellDetectionContext CreateContextWithoutCycles()
    {
        var nodes = new[]
        {
            CreateNode("A"),
            CreateNode("B")
        };

        var graph = new DependencyGraph
        {
            Nodes = nodes,
            Edges = Array.Empty<GraphEdge>(),
            NodeIndex = nodes.ToDictionary(n => n.Id)
        };

        var metrics = new GraphMetrics
        {
            NodeCount = nodes.Length,
            EdgeCount = 0,
            Density = 0,
            StronglyConnectedComponents = Array.Empty<StronglyConnectedComponent>(),
            Cycles = Array.Empty<DependencyCycle>(),
            PageRankScores = new Dictionary<string, double>(),
            BetweennessCentrality = new Dictionary<string, double>(),
            ClosenessCentrality = new Dictionary<string, double>(),
            CouplingMetrics = new Dictionary<string, CouplingMetrics>(),
            Communities = Array.Empty<Community>(),
            ArchitectureEntropy = 0,
            Hotspots = Array.Empty<ArchitectureHotspot>()
        };

        return new SmellDetectionContext
        {
            AnalysisResult = CreateEmptyAnalysisResult(),
            Graph = graph,
            Metrics = metrics
        };
    }

    private GraphNode CreateNode(string id)
    {
        return new GraphNode
        {
            Id = id,
            Name = id,
            Kind = NodeKind.Type,
            Layer = "Domain",
            Metadata = new Dictionary<string, object>()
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