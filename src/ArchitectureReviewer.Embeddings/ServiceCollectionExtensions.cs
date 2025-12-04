using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.Embeddings.Chunking;
using ArchitectureReviewer.Embeddings.Generation;
using Microsoft.Extensions.DependencyInjection;

namespace ArchitectureReviewer.Embeddings;

/// <summary>
/// Extension methods for registering embeddings services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds embeddings and similarity search services to the DI container
    /// </summary>
    public static IServiceCollection AddArchitectureEmbeddings(this IServiceCollection services)
    {
        if (services == null) throw new ArgumentNullException(nameof(services));

        services.AddSingleton<CodeChunker>();
        services.AddSingleton<EmbeddingGenerator>();
        services.AddSingleton<IEmbeddingService, EmbeddingService>();

        return services;
    }
}