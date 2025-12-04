using ArchitectureReviewer.Embeddings.Enums;
using ArchitectureReviewer.Embeddings.Generation;
using ArchitectureReviewer.Embeddings.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class EmbeddingGeneratorTests
{
    [Fact]
    public void GenerateEmbeddings_ShouldCreateVectorsOfCorrectDimension()
    {
        // Arrange
        var config = new ArchitectureReviewer.Core.Configuration.EmbeddingsConfiguration
        {
            VectorDimension = 384,
            IndexType = "HNSW",
            HNSW = new ArchitectureReviewer.Core.Configuration.HNSWConfiguration(),
            StoragePath = "./test",
            ChunkSize = 512,
            ChunkOverlap = 50
        };

        var generator = new EmbeddingGenerator(NullLogger<EmbeddingGenerator>.Instance, config);
        var chunks = CreateTestChunks();

        // Act
        var embeddings = generator.GenerateEmbeddings(chunks);

        // Assert
        embeddings.Should().NotBeEmpty();
        embeddings.Values.Should().AllSatisfy(v => v.Length.Should().Be(384));
    }

    [Fact]
    public void GenerateEmbeddings_ShouldNormalizeVectors()
    {
        // Arrange
        var config = new ArchitectureReviewer.Core.Configuration.EmbeddingsConfiguration
        {
            VectorDimension = 384,
            IndexType = "HNSW",
            HNSW = new ArchitectureReviewer.Core.Configuration.HNSWConfiguration(),
            StoragePath = "./test",
            ChunkSize = 512,
            ChunkOverlap = 50
        };

        var generator = new EmbeddingGenerator(NullLogger<EmbeddingGenerator>.Instance, config);
        var chunks = CreateTestChunks();

        // Act
        var embeddings = generator.GenerateEmbeddings(chunks);

        // Assert
        foreach (var vector in embeddings.Values)
        {
            var magnitude = Math.Sqrt(vector.Sum(v => v * v));
            magnitude.Should().BeApproximately(1.0, 0.01);
        }
    }

    private List<CodeChunk> CreateTestChunks()
    {
        return new List<CodeChunk>
        {
            new CodeChunk
            {
                ChunkId = "chunk1",
                ComponentId = "TestType",
                ComponentName = "Test.TestType",
                ChunkType = ChunkType.TypeDefinition,
                Content = "public class TestType { public void Method() { } }",
                Metadata = new Dictionary<string, object>()
            }
        };
    }
}