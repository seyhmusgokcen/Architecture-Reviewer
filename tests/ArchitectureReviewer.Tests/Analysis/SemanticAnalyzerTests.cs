using ArchitectureReviewer.Analysis.Analyzers;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.Logging.Abstractions;
using FluentAssertions;
using Xunit;

public class SemanticAnalyzerTests
{
    private readonly SemanticAnalyzer _analyzer;

    public SemanticAnalyzerTests()
    {
        _analyzer = new SemanticAnalyzer(NullLogger<SemanticAnalyzer>.Instance);
    }

    [Fact]
    public async Task ExtractSemanticContextsAsync_ShouldDetectReflection()
    {
        // Arrange
        var code = @"
                    using System;
                    public class TestClass
                    {
                        public void UseReflection()
                        {
                            var type = Type.GetType(""SomeType"");
                        }
                    }";

        var (root, semanticModel) = await ParseCode(code);

        // Act
        var contexts = _analyzer.ExtractSemanticContexts(root, semanticModel, default);

        // Assert
        contexts.Should().Contain(c => c.UsesReflection);
    }

    [Fact]
    public async Task ExtractSemanticContextsAsync_ShouldDetectAsyncBoundaries()
    {
        // Arrange
        var code = @"
                    using System.Threading.Tasks;
                    public class TestClass
                    {
                        public async Task TestMethod()
                        {
                            await Task.Delay(100);
                            await SomeAsyncMethod();
                        }
                
                        private async Task SomeAsyncMethod() { }
                    }";

        var (root, semanticModel) = await ParseCode(code);

        // Act
        var contexts = _analyzer.ExtractSemanticContexts(root, semanticModel, default);

        // Assert
        contexts.Should().Contain(c => c.AsyncBoundaries.Any());
    }

    private async Task<(Microsoft.CodeAnalysis.SyntaxNode, Microsoft.CodeAnalysis.SemanticModel)> ParseCode(string code)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        var compilation = CSharpCompilation.Create("Test")
                                           .AddReferences(
                                               Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                                               Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(typeof(Task).Assembly.Location))
                                           .AddSyntaxTrees(syntaxTree);

        var semanticModel = compilation.GetSemanticModel(syntaxTree);
        var root = await syntaxTree.GetRootAsync();
        return (root, semanticModel);
    }
}