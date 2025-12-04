using ArchitectureReviewer.Core.Configuration;
using FluentValidation;

namespace ArchitectureReviewer.Core.Validators;


/// <summary>
/// Validator for EmbeddingsConfiguration
/// </summary>
public sealed class EmbeddingsConfigurationValidator : AbstractValidator<EmbeddingsConfiguration>
{
    public EmbeddingsConfigurationValidator()
    {
        RuleFor(x => x.VectorDimension).GreaterThan(0).LessThanOrEqualTo(4096);
        RuleFor(x => x.IndexType).NotEmpty().Must(x => x is "HNSW" or "FAISS" or "SQLite");
        RuleFor(x => x.StoragePath).NotEmpty();
        RuleFor(x => x.ChunkSize).GreaterThan(0).LessThanOrEqualTo(8192);
        RuleFor(x => x.ChunkOverlap).GreaterThanOrEqualTo(0);
        RuleFor(x => x.HNSW).NotNull();
    }
}