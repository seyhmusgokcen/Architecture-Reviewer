using ArchitectureReviewer.Analysis.SmellDetection;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using FluentAssertions;
using Xunit;

public class AnemicDomainModelDetectorTests
{
    [Fact]
    public void Detect_WithAnemicModel_ShouldIdentify()
    {
        // Arrange
        var type = CreateAnemicDomainType();
        var context = CreateContextWithType(type);
        var detector = new AnemicDomainModelDetector();

        // Act
        var smells = detector.Detect(context);

        // Assert
        smells.Should().NotBeEmpty();
        smells.First().Type.Should().Be(SmellType.AnemicDomainModel);
    }

    [Fact]
    public void Detect_WithRichModel_ShouldNotDetect()
    {
        // Arrange
        var type = CreateRichDomainType();
        var context = CreateContextWithType(type);
        var detector = new AnemicDomainModelDetector();

        // Act
        var smells = detector.Detect(context);

        // Assert
        smells.Should().BeEmpty();
    }

    private TypeInfo CreateAnemicDomainType()
    {
        return new TypeInfo
        {
            TypeId = "AnemicModel",
            FullName = "Domain.AnemicModel",
            Namespace = "Domain",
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
            CyclomaticComplexity = 1,
            Layer = "Domain"
        };
    }

    private TypeInfo CreateRichDomainType()
    {
        return new TypeInfo
        {
            TypeId = "RichModel",
            FullName = "Domain.RichModel",
            Namespace = "Domain",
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
            CyclomaticComplexity = 20,
            Layer = "Domain"
        };
    }

    private SmellDetectionContext CreateContextWithType(TypeInfo type)
    {
        var properties = type.TypeId == "AnemicModel"
                                     ? CreateManyProperties(type, 5)
                                     : CreateManyProperties(type, 3);

        var methods = type.TypeId == "RichModel"
                                  ? CreateComplexMethods(type, 5)
                                  : CreateSimpleMethods(type, 1);

        return new SmellDetectionContext
        {
            AnalysisResult = new CodeAnalysisResult
            {
                Types = new[] { type },
                Methods = methods,
                Properties = properties,
                Invocations = Array.Empty<InvocationInfo>(),
                InheritanceRelations = Array.Empty<InheritanceRelation>(),
                Dependencies = Array.Empty<DependencyRelation>(),
                SemanticContexts = new Dictionary<string, SemanticContext>()
            },
            Graph = new DependencyGraph
            {
                Nodes = Array.Empty<GraphNode>(),
                Edges = Array.Empty<GraphEdge>(),
                NodeIndex = new Dictionary<string, GraphNode>()
            },
            Metrics = CreateEmptyMetrics()
        };
    }

    private PropertyInfo[] CreateManyProperties(TypeInfo type, int count)
    {
        var properties = new List<PropertyInfo>();
        for (int i = 0; i < count; i++)
        {
            properties.Add(new PropertyInfo
            {
                PropertyId = $"{type.TypeId}::Prop{i}",
                Name = $"Property{i}",
                TypeId = type.TypeId,
                PropertyType = "string",
                Accessibility = AccessModifier.Public,
                HasGetter = true,
                HasSetter = true,
                IsAutoProperty = true
            });
        }
        return properties.ToArray();
    }

    private MethodInfo[] CreateSimpleMethods(TypeInfo type, int count)
    {
        var methods = new List<MethodInfo>();
        for (int i = 0; i < count; i++)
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
                LineCount = 5
            });
        }
        return methods.ToArray();
    }

    private MethodInfo[] CreateComplexMethods(TypeInfo type, int count)
    {
        var methods = new List<MethodInfo>();
        for (int i = 0; i < count; i++)
        {
            methods.Add(new MethodInfo
            {
                MethodId = $"{type.TypeId}::Method{i}",
                Name = $"BusinessMethod{i}",
                TypeId = type.TypeId,
                Accessibility = AccessModifier.Public,
                IsAsync = false,
                IsStatic = false,
                IsVirtual = false,
                IsOverride = false,
                ParameterCount = 2,
                Parameters = Array.Empty<ParameterInfo>(),
                ReturnType = "bool",
                CyclomaticComplexity = 5,
                LineCount = 20
            });
        }
        return methods.ToArray();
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