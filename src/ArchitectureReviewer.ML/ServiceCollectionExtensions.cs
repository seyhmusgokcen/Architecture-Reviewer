using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.ML.FeatureExtraction;
using ArchitectureReviewer.ML.Inference;
using ArchitectureReviewer.ML.Training;
using Microsoft.Extensions.DependencyInjection;

namespace ArchitectureReviewer.ML;

/// <summary>
/// Extension methods for registering ML services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds ML classification services to the DI container
    /// </summary>
    public static IServiceCollection AddArchitectureMachineLearning(this IServiceCollection services)
    {
        if (services == null) throw new ArgumentNullException(nameof(services));

        services.AddSingleton<ArchitectureFeatureExtractor>();
        services.AddSingleton<IMLClassificationService, MLTrainingService>();
        services.AddSingleton<MLInferenceService>();

        return services;
    }
}