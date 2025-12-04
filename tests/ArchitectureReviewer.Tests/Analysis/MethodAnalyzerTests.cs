using ArchitectureReviewer.Analysis.Analyzers;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.Logging.Abstractions;
using FluentAssertions;
using Xunit;

public class MethodAnalyzerTests
{
    private readonly MethodAnalyzer _analyzer;

    public MethodAnalyzerTests()
    {
        _analyzer = new MethodAnalyzer(NullLogger<MethodAnalyzer>.Instance);
    }

    [Fact]
    public async Task ExtractMethodsAsync_ShouldCaptureBasicMethodInfo()
    {
        // Arrange
        var code = @"
            public class TestClass
            {
                public void SimpleMethod() { }
                public async Task AsyncMethod() { }
                public static int StaticMethod() { return 0; }
            }";

        var (root, semanticModel) = await ParseCode(code);

        // Act
        var methods = _analyzer.ExtractMethods(root, semanticModel, default);

        // Assert
        methods.Should().HaveCount(3);
        methods.Should().Contain(m => m.Name == "SimpleMethod");
        methods.Should().Contain(m => m.Name == "AsyncMethod" && m.IsAsync);
        methods.Should().Contain(m => m.Name == "StaticMethod" && m.IsStatic);
    }

    [Fact]
    public async Task ExtractMethodsAsync_ShouldCalculateComplexity()
    {
        // Arrange
        var code = @"
            public class TestClass
            {
                public void ComplexMethod(int x)
                {
                    if (x > 0)
                    {
                        for (int i = 0; i < x; i++)
                        {
                            if (i % 2 == 0)
                            {
                                Console.WriteLine(i);
                            }
                        }
                    }
                }
            }";

        var (root, semanticModel) = await ParseCode(code);

        // Act
        var methods = _analyzer.ExtractMethods(root, semanticModel, default);

        // Assert
        var method = methods.First();
        method.CyclomaticComplexity.Should().BeGreaterThan(1);
    }

    [Fact]
    public async Task ExtractMethodsAsync_ShouldCaptureParameters()
    {
        // Arrange
        var code = @"
            public class TestClass
            {
                public void MethodWithParameters(string name, int age, bool isActive = true)
                {
                }
            }";

        var (root, semanticModel) = await ParseCode(code);

        // Act
        var methods = _analyzer.ExtractMethods(root, semanticModel, default);

        // Assert
        var method = methods.First();
        method.ParameterCount.Should().Be(3);
        method.Parameters.Should().HaveCount(3);
        method.Parameters.Should().Contain(p => p.Name == "name" && p.Type.Contains("string"));
        method.Parameters.Should().Contain(p => p.Name == "isActive" && p.IsOptional);
    }

    private async Task<(Microsoft.CodeAnalysis.SyntaxNode, Microsoft.CodeAnalysis.SemanticModel)> ParseCode(string code)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        var compilation = CSharpCompilation.Create("Test")
                                           .AddReferences(
                                               Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                                               Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(typeof(Console).Assembly.Location),
                                               Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(typeof(Task).Assembly.Location))
                                           .AddSyntaxTrees(syntaxTree);

        var semanticModel = compilation.GetSemanticModel(syntaxTree);
        var root = await syntaxTree.GetRootAsync();
        return (root, semanticModel);
    }
}