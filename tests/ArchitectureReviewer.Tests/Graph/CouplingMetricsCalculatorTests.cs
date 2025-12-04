using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using ArchitectureReviewer.Graph.Metrics;
using FluentAssertions;
using Xunit;

public class CouplingMetricsCalculatorTests
{
    [Fact]
    public void CalculateMetrics_ShouldComputeFanInAndFanOut()
    {
        // Arrange
        var nodes = new List<GraphNode>
        {
            new() { Id = "A", Name = "A", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "B", Name = "B", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "C", Name = "C", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() }
        };

        var edges = new List<GraphEdge>
        {
            CreateEdge("A", "B"),
            CreateEdge("A", "C"),
            CreateEdge("B", "C")
        };

        var graph = new DependencyGraph
        {
            Nodes = nodes,
            Edges = edges,
            NodeIndex = nodes.ToDictionary(n => n.Id)
        };

        var calculator = new CouplingMetricsCalculator(graph);

        // Act
        var metrics = calculator.CalculateMetrics();

        // Assert
        metrics["A"].FanOut.Should().Be(2);
        metrics["A"].FanIn.Should().Be(0);
        metrics["C"].FanIn.Should().Be(2);
        metrics["C"].FanOut.Should().Be(0);
    }

    [Fact]
    public void CalculateMetrics_ShouldComputeInstability()
    {
        // Arrange
        var nodes = new List<GraphNode>
        {
            new() { Id = "A", Name = "A", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "B", Name = "B", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() }
        };

        var edges = new List<GraphEdge>
        {
            CreateEdge("A", "B")
        };

        var graph = new DependencyGraph
        {
            Nodes = nodes,
            Edges = edges,
            NodeIndex = nodes.ToDictionary(n => n.Id)
        };

        var calculator = new CouplingMetricsCalculator(graph);

        // Act
        var metrics = calculator.CalculateMetrics();

        // Assert
        metrics["A"].Instability.Should().Be(1.0); // Only outgoing, highly unstable
        metrics["B"].Instability.Should().Be(0.0); // Only incoming, stable
    }

    [Fact]
    public void CalculateMetrics_ShouldComputeDistanceFromMainSequence()
    {
        // Arrange
        var graph = CreateSimpleGraph();
        var calculator = new CouplingMetricsCalculator(graph);

        // Act
        var metrics = calculator.CalculateMetrics();

        // Assert
        foreach (var metric in metrics.Values)
        {
            metric.DistanceFromMainSequence.Should().BeInRange(0.0, 1.0);
        }
    }

    private DependencyGraph CreateSimpleGraph()
    {
        var nodes = new List<GraphNode>
        {
            new() { Id = "A", Name = "A", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "B", Name = "B", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() }
        };

        var edges = new List<GraphEdge>
        {
            CreateEdge("A", "B")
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