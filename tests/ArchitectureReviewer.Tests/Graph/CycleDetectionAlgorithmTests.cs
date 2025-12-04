using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using ArchitectureReviewer.Graph.Algorithms;
using FluentAssertions;
using Xunit;

public class CycleDetectionAlgorithmTests
{
    [Fact]
    public void DetectCycles_WithSimpleCycle_ShouldDetect()
    {
        // Arrange
        var graph = CreateCyclicGraph();
        var algorithm = new CycleDetectionAlgorithm(graph);

        // Act
        var cycles = algorithm.DetectCycles();

        // Assert
        cycles.Should().NotBeEmpty();
        cycles.First().Path.Should().HaveCountGreaterOrEqualTo(3);
    }

    [Fact]
    public void DetectCycles_WithNoCycles_ShouldReturnEmpty()
    {
        // Arrange
        var graph = CreateAcyclicGraph();
        var algorithm = new CycleDetectionAlgorithm(graph);

        // Act
        var cycles = algorithm.DetectCycles();

        // Assert
        cycles.Should().BeEmpty();
    }

    [Fact]
    public void DetectCycles_ShouldCalculateCycleSeverity()
    {
        // Arrange
        var graph = CreateCyclicGraph();
        var algorithm = new CycleDetectionAlgorithm(graph);

        // Act
        var cycles = algorithm.DetectCycles();

        // Assert
        cycles.Should().AllSatisfy(c => c.Severity.Should().BeGreaterThan(0));
    }

    private DependencyGraph CreateCyclicGraph()
    {
        var nodes = new List<GraphNode>
        {
            new() { Id = "A", Name = "A", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "B", Name = "B", Kind = NodeKind.Type, Layer = "Application", Metadata = new Dictionary<string, object>() },
            new() { Id = "C", Name = "C", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() }
        };

        var edges = new List<GraphEdge>
        {
            CreateEdge("A", "B"),
            CreateEdge("B", "C"),
            CreateEdge("C", "A")
        };

        return new DependencyGraph
        {
            Nodes = nodes,
            Edges = edges,
            NodeIndex = nodes.ToDictionary(n => n.Id)
        };
    }

    private DependencyGraph CreateAcyclicGraph()
    {
        var nodes = new List<GraphNode>
        {
            new() { Id = "A", Name = "A", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "B", Name = "B", Kind = NodeKind.Type, Layer = "Application", Metadata = new Dictionary<string, object>() },
            new() { Id = "C", Name = "C", Kind = NodeKind.Type, Layer = "Infrastructure", Metadata = new Dictionary<string, object>() }
        };

        var edges = new List<GraphEdge>
        {
            CreateEdge("A", "B"),
            CreateEdge("B", "C")
        };

        return new DependencyGraph
        {
            Nodes = nodes,
            Edges = edges,
            NodeIndex = nodes.ToDictionary(n => n.Id)
        };
    }

    private GraphEdge CreateEdge(string source, string target)
    {
        return new GraphEdge
        {
            SourceId = source,
            TargetId = target,
            Kind = EdgeKind.Dependency,
            Weight = 1.0,
            Metadata = new Dictionary<string, object>()
        };
    }
}