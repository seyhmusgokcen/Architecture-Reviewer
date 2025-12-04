using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using ArchitectureReviewer.Graph.Algorithms;
using FluentAssertions;
using Xunit;

public class PageRankAlgorithmTests
{
    [Fact]
    public void ComputePageRank_WithSimpleGraph_ShouldConverge()
    {
        // Arrange
        var graph = CreateSimpleGraph();
        var algorithm = new PageRankAlgorithm(graph);

        // Act
        var ranks = algorithm.ComputePageRank();

        // Assert
        ranks.Should().NotBeEmpty();
        ranks.Values.Sum().Should().BeApproximately(1.0, 0.01);
        ranks.Values.Should().AllSatisfy(v => v.Should().BeGreaterOrEqualTo(0));
    }

    [Fact]
    public void ComputePageRank_HubNode_ShouldHaveHigherRank()
    {
        // Arrange
        var nodes = new List<GraphNode>
        {
            new() { Id = "Hub", Name = "Hub", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "A", Name = "A", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "B", Name = "B", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "C", Name = "C", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() }
        };

        var edges = new List<GraphEdge>
        {
            CreateEdge("A", "Hub", 1.0),
            CreateEdge("B", "Hub", 1.0),
            CreateEdge("C", "Hub", 1.0)
        };

        var graph = new DependencyGraph
        {
            Nodes = nodes,
            Edges = edges,
            NodeIndex = nodes.ToDictionary(n => n.Id)
        };

        var algorithm = new PageRankAlgorithm(graph);

        // Act
        var ranks = algorithm.ComputePageRank();

        // Assert
        ranks["Hub"].Should().BeGreaterThan(ranks["A"]);
        ranks["Hub"].Should().BeGreaterThan(ranks["B"]);
        ranks["Hub"].Should().BeGreaterThan(ranks["C"]);
    }

    private DependencyGraph CreateSimpleGraph()
    {
        var nodes = new List<GraphNode>
        {
            new() { Id = "A", Name = "A", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "B", Name = "B", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() },
            new() { Id = "C", Name = "C", Kind = NodeKind.Type, Layer = "Domain", Metadata = new Dictionary<string, object>() }
        };

        var edges = new List<GraphEdge>
        {
            CreateEdge("A", "B", 1.0),
            CreateEdge("B", "C", 1.0),
            CreateEdge("C", "A", 1.0)
        };

        return new DependencyGraph
        {
            Nodes = nodes,
            Edges = edges,
            NodeIndex = nodes.ToDictionary(n => n.Id)
        };
    }

    private GraphEdge CreateEdge(string source, string target, double weight)
    {
        return new GraphEdge
        {
            SourceId = source,
            TargetId = target,
            Kind = EdgeKind.Dependency,
            Weight = weight,
            Metadata = new Dictionary<string, object>()
        };
    }
}