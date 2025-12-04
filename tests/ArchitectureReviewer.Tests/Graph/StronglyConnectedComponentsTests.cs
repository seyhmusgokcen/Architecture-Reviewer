using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using ArchitectureReviewer.Graph.Algorithms;
using FluentAssertions;
using Xunit;

namespace ArchitectureReviewer.Tests.Graph;

public class StronglyConnectedComponentsTests
{
    [Fact]
    public void FindComponents_WithSimpleCycle_ShouldDetectSCC()
    {
        // Arrange
        var graph = CreateGraphWithCycle();
        var algorithm = new StronglyConnectedComponentsAlgorithm(graph);

        // Act
        var components = algorithm.FindComponents();

        // Assert
        components.Should().NotBeEmpty();
        components.Should().Contain(c => c.Size >= 2);
    }

    [Fact]
    public void FindComponents_WithNoCycles_ShouldReturnEmpty()
    {
        // Arrange
        var graph = CreateAcyclicGraph();
        var algorithm = new StronglyConnectedComponentsAlgorithm(graph);

        // Act
        var components = algorithm.FindComponents();

        // Assert
        components.Should().BeEmpty();
    }

    [Fact]
    public void FindComponents_WithMultipleCycles_ShouldDetectAll()
    {
        // Arrange
        var nodes = new List<GraphNode>
        {
            new() { Id = "A", Name = "A", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "B", Name = "B", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "C", Name = "C", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "D", Name = "D", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() }
        };

        var edges = new List<GraphEdge>
        {
            CreateEdge("A", "B"),
            CreateEdge("B", "A"),
            CreateEdge("C", "D"),
            CreateEdge("D", "C")
        };

        var graph = new DependencyGraph
        {
            Nodes = nodes,
            Edges = edges,
            NodeIndex = nodes.ToDictionary(n => n.Id)
        };

        var algorithm = new StronglyConnectedComponentsAlgorithm(graph);

        // Act
        var components = algorithm.FindComponents();

        // Assert
        components.Should().HaveCountGreaterOrEqualTo(2);
    }

    private DependencyGraph CreateGraphWithCycle()
    {
        var nodes = new List<GraphNode>
        {
            new() { Id = "A", Name = "A", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "B", Name = "B", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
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
            new() { Id = "B", Name = "B", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "C", Name = "C", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() }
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