using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.Validators;
using FluentAssertions;
using Xunit;

public class EmbeddingsConfigurationTests
{
    [Theory]
    [InlineData(128)]
    [InlineData(256)]
    [InlineData(384)]
    [InlineData(512)]
    public void VectorDimension_ShouldAcceptStandardValues(int dimension)
    {
        // Arrange
        var config = new EmbeddingsConfiguration
        {
            VectorDimension = dimension,
            IndexType = "HNSW",
            HNSW = new HNSWConfiguration(),
            StoragePath = "./test",
            ChunkSize = 512,
            ChunkOverlap = 50
        };
        var validator = new EmbeddingsConfigurationValidator();

        // Act
        var result = validator.Validate(config);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("HNSW")]
    [InlineData("FAISS")]
    [InlineData("SQLite")]
    public void IndexType_ShouldAcceptValidTypes(string indexType)
    {
        // Arrange
        var config = new EmbeddingsConfiguration
        {
            VectorDimension = 384,
            IndexType = indexType,
            HNSW = new HNSWConfiguration(),
            StoragePath = "./test",
            ChunkSize = 512,
            ChunkOverlap = 50
        };
        var validator = new EmbeddingsConfigurationValidator();

        // Act
        var result = validator.Validate(config);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}