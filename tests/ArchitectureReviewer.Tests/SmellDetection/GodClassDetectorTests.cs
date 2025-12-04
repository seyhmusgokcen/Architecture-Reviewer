using ArchitectureReviewer.Analysis.SmellDetection;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using FluentAssertions;
using Xunit;

namespace ArchitectureReviewer.Tests.SmellDetection;

public class GodClassDetectorTests
{
    [Fact]
    public void Detect_WithLargeClass_ShouldIdentifyGodClass()
    {
        // Arrange
        var type = CreateLargeType();
        var context = CreateContext(new[] { type });
        var detector = new GodClassDetector();

        // Act
        var smells = detector.Detect(context);

        // Assert
        smells.Should().NotBeEmpty();
        smells.Should().Contain(s => s.Type == SmellType.GodClass);
    }

    [Fact]
    public void Detect_WithSmallClass_ShouldNotDetect()
    {
        // Arrange
        var type = CreateSmallType();
        var context = CreateContext(new[] { type });
        var detector = new GodClassDetector();

        // Act
        var smells = detector.Detect(context);

        // Assert
        smells.Should().BeEmpty();
    }

    private TypeInfo CreateLargeType()
    {
        return new TypeInfo
        {
            TypeId = "LargeClass",
            FullName = "Test.LargeClass",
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
            LineCount = 600,
            CyclomaticComplexity = 60,
            Layer = "Domain"
        };
    }

    private TypeInfo CreateSmallType()
    {
        return new TypeInfo
        {
            TypeId = "SmallClass",
            FullName = "Test.SmallClass",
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
            LineCount = 50,
            CyclomaticComplexity = 5,
            Layer = "Domain"
        };
    }

    private SmellDetectionContext CreateContext(TypeInfo[] types)
    {
        return new SmellDetectionContext
        {
            AnalysisResult = new CodeAnalysisResult
            {
                Types = types,
                Methods = CreateMethodsForTypes(types),
                Properties = Array.Empty<PropertyInfo>(),
                Invocations = Array.Empty<InvocationInfo>(),
                InheritanceRelations = Array.Empty<InheritanceRelation>(),
                Dependencies = Array.Empty<DependencyRelation>(),
                SemanticContexts = new Dictionary<string, SemanticContext>()
            },
            Graph = CreateEmptyGraph(),
            Metrics = CreateEmptyMetrics()
        };
    }

    private MethodInfo[] CreateMethodsForTypes(TypeInfo[] types)
    {
        var methods = new List<MethodInfo>();

        foreach (var type in types)
        {
            var methodCount = type.LineCount / 20;
            for (int i = 0; i < methodCount; i++)
            {
                methods.Add(new MethodInfo
                {
                    MethodId = $"{type.TypeId}::Method{i}",
                    Name = $"Method{i}",
                    TypeId = type.TypeId,
                    Accessibility = AccessModifier.Public,
                    IsAsync = false,
                    IsStatic = false,
                    IsVirtual = false,
                    IsOverride = false,
                    ParameterCount = 0,
                    Parameters = Array.Empty<ParameterInfo>(),
                    ReturnType = "void",
                    CyclomaticComplexity = 1,
                    LineCount = 10
                });
            }
        }

        return methods.ToArray();
    }

    private DependencyGraph CreateEmptyGraph()
    {
        return new DependencyGraph
        {
            Nodes = Array.Empty<GraphNode>(),
            Edges = Array.Empty<GraphEdge>(),
            NodeIndex = new Dictionary<string, GraphNode>()
        };
    }

    private GraphMetrics CreateEmptyMetrics()
    {
        return new GraphMetrics
        {
            NodeCount = 0,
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
    }
}
