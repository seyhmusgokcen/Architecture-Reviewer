using ArchitectureReviewer.Analysis.Analyzers;
using ArchitectureReviewer.Core.Enums;
using FluentAssertions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ArchitectureReviewer.Tests.Analysis;

public class TypeAnalyzerTests
{
    private readonly TypeAnalyzer _analyzer;

    public TypeAnalyzerTests()
    {
        _analyzer = new TypeAnalyzer(NullLogger<TypeAnalyzer>.Instance);
    }

    [Fact]
    public async Task ExtractTypesAsync_WithSimpleClass_ShouldExtractCorrectly()
    {
        // Arrange
        var code = @"
            namespace TestNamespace
            {
                public class TestClass
                {
                    public int Property { get; set; }
                    public void Method() { }
                }
            }";

        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        var compilation = CSharpCompilation.Create("Test")
            .AddReferences(Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(typeof(object).Assembly.Location))
            .AddSyntaxTrees(syntaxTree);
        var semanticModel = compilation.GetSemanticModel(syntaxTree);
        var root = await syntaxTree.GetRootAsync();

        // Act
        var types = _analyzer.ExtractTypes(root, semanticModel, "TestProject", default);

        // Assert
        types.Should().HaveCount(1);
        var type = types.First();
        type.FullName.Should().Contain("TestClass");
        type.Namespace.Should().Be("TestNamespace");
        type.Kind.Should().Be(TypeKind.Class);
        type.Accessibility.Should().Be(AccessModifier.Public);
    }

    [Fact]
    public async Task ExtractTypesAsync_WithInterface_ShouldIdentifyCorrectly()
    {
        // Arrange
        var code = @"
            namespace TestNamespace
            {
                public interface ITestInterface
                {
                    void DoSomething();
                }
            }";

        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        var compilation = CSharpCompilation.Create("Test")
            .AddReferences(Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(typeof(object).Assembly.Location))
            .AddSyntaxTrees(syntaxTree);
        var semanticModel = compilation.GetSemanticModel(syntaxTree);
        var root = await syntaxTree.GetRootAsync();

        // Act
        var types = _analyzer.ExtractTypes(root, semanticModel, "TestProject", default);

        // Assert
        types.Should().HaveCount(1);
        types.First().Kind.Should().Be(TypeKind.Interface);
    }

    [Fact]
    public async Task ExtractTypesAsync_WithGenericClass_ShouldCaptureGenericParameters()
    {
        // Arrange
        var code = @"
            namespace TestNamespace
            {
                public class GenericClass<T, U>
                {
                    public T Property { get; set; }
                }
            }";

        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        var compilation = CSharpCompilation.Create("Test")
            .AddReferences(Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(typeof(object).Assembly.Location))
            .AddSyntaxTrees(syntaxTree);
        var semanticModel = compilation.GetSemanticModel(syntaxTree);
        var root = await syntaxTree.GetRootAsync();

        // Act
        var types = _analyzer.ExtractTypes(root, semanticModel, "TestProject", default);

        // Assert
        var type = types.First();
        type.IsGeneric.Should().BeTrue();
        type.GenericParameters.Should().HaveCount(2);
        type.GenericParameters.Should().Contain("T");
        type.GenericParameters.Should().Contain("U");
    }

    [Theory]
    [InlineData("public", AccessModifier.Public)]
    [InlineData("private", AccessModifier.Private)]
    [InlineData("internal", AccessModifier.Internal)]
    [InlineData("protected", AccessModifier.Protected)]
    public async Task ExtractTypesAsync_ShouldMapAccessModifierCorrectly(string modifier, AccessModifier expected)
    {
        // Arrange
        var code = $@"
            namespace TestNamespace
            {{
                {modifier} class TestClass {{ }}
            }}";

        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        var compilation = CSharpCompilation.Create("Test")
                                           .AddReferences(Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(typeof(object).Assembly.Location))
                                           .AddSyntaxTrees(syntaxTree);

        var semanticModel = compilation.GetSemanticModel(syntaxTree);
        var root = await syntaxTree.GetRootAsync();

        // Act
        var types = _analyzer.ExtractTypes(root, semanticModel, "TestProject", default);

        // Assert
        types.First().Accessibility.Should().Be(expected);
    }
}