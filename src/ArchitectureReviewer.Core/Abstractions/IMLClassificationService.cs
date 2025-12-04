using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Core.Abstractions;

/// <summary>
/// Service for ML-based architecture classification
/// </summary>
public interface IMLClassificationService
{
    /// <summary>
    /// Trains ML models on architecture features
    /// </summary>
    Task<MLTrainingResult> TrainModelsAsync(IReadOnlyList<ArchitectureFeatureSet> trainingData, CancellationToken cancellationToken = default);

    /// <summary>
    /// Performs inference using trained models
    /// </summary>
    Task<MLInferenceResult> PredictAsync(ArchitectureFeatureSet features, CancellationToken cancellationToken = default);
}