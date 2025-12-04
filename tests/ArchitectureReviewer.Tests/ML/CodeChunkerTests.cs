using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using ArchitectureReviewer.Embeddings.Chunking;
using ArchitectureReviewer.Embeddings.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class CodeChunkerTests
{
    [Fact]
    public void ExtractChunks_ShouldCreateChunksForTypes()
    {
        // Arrange
        var config = CreateTestConfig();
        var chunker = new CodeChunker(NullLogger<CodeChunker>.Instance, config);
        var analysisResult = CreateTestAnalysisResult();

        // Act
        var chunks = chunker.ExtractChunks(analysisResult);

        // Assert
        chunks.Should().NotBeEmpty();
        chunks.Should().Contain(c => c.ChunkType == ChunkType.TypeDefinition);
    }

    [Fact]
    public void ExtractChunks_ShouldRespectChunkSize()
    {
        // Arrange
        var config = CreateTestConfig();
        var chunker = new CodeChunker(NullLogger<CodeChunker>.Instance, config);
        var analysisResult = CreateTestAnalysisResult();

        // Act
        var chunks = chunker.ExtractChunks(analysisResult);

        // Assert
        chunks.Should().AllSatisfy(c => c.Content.Length.Should().BeLessOrEqualTo(config.ChunkSize + 100));
    }

    private ArchitectureReviewer.Core.Configuration.EmbeddingsConfiguration CreateTestConfig()
    {
        return new ArchitectureReviewer.Core.Configuration.EmbeddingsConfiguration
        {
            VectorDimension = 384,
            IndexType = "HNSW",
            HNSW = new ArchitectureReviewer.Core.Configuration.HNSWConfiguration(),
            StoragePath = "./test",
            ChunkSize = 512,
            ChunkOverlap = 50
        };
    }

    private CodeAnalysisResult CreateTestAnalysisResult()
    {
        var type = new TypeInfo
        {
            TypeId = "TestType",
            FullName = "Test.TestType",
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
            LineCount = 100,
            CyclomaticComplexity = 10,
            Layer = "Domain"
        };

        return new CodeAnalysisResult
        {
            Types = new[] { type },
            Methods = Array.Empty<MethodInfo>(),
            Properties = Array.Empty<PropertyInfo>(),
            Invocations = Array.Empty<InvocationInfo>(),
            InheritanceRelations = Array.Empty<InheritanceRelation>(),
            Dependencies = Array.Empty<DependencyRelation>(),
            SemanticContexts = new Dictionary<string, SemanticContext>()
        };
    }
}