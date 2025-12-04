using ArchitectureReviewer.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace ArchitectureReviewer.Graph;

/// <summary>
/// Extension methods for registering graph services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds graph analysis services to the DI container
    /// </summary>
    public static IServiceCollection AddArchitectureGraph(this IServiceCollection services)
    {
        if (services == null) throw new ArgumentNullException(nameof(services));

        services.AddSingleton<IDependencyGraphBuilder, DependencyGraphBuilder>();
        services.AddSingleton<IGraphAlgorithmService, GraphAlgorithmService>();

        return services;
    }
}