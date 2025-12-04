using System.Diagnostics;
using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.Models;
using ArchitectureReviewer.ML.Models;
using Microsoft.Extensions.Logging;
using Microsoft.ML;

namespace ArchitectureReviewer.ML.Training;

/// <summary>
/// Service for training ML models
/// </summary>
public sealed class MLTrainingService : IMLClassificationService
{
    private readonly ILogger<MLTrainingService> _logger;
    private readonly MLConfiguration _config;
    private readonly MLContext _mlContext;

    public MLTrainingService(ILogger<MLTrainingService> logger, MLConfiguration config)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _mlContext = new MLContext(seed: 42);
    }

    public async Task<MLTrainingResult> TrainModelsAsync(IReadOnlyList<ArchitectureFeatureSet> trainingData, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting ML model training with {Count} samples", trainingData.Count);

        var stopwatch = Stopwatch.StartNew();

        Directory.CreateDirectory(_config.ModelStoragePath);

        _logger.LogInformation("Training smell classification model");
        var smellMetrics = await TrainSmellClassificationModelAsync(trainingData, cancellationToken);

        _logger.LogInformation("Training severity classification model");
        var severityMetrics = await TrainSeverityClassificationModelAsync(trainingData, cancellationToken);

        _logger.LogInformation("Training hotspot detection model");
        var hotspotMetrics = await TrainHotspotDetectionModelAsync(trainingData, cancellationToken);

        stopwatch.Stop();

        var result = new MLTrainingResult
        {
            TrainingTimestamp = DateTime.UtcNow,
            TrainingDuration = stopwatch.Elapsed,
            SmellClassificationMetrics = smellMetrics,
            SeverityClassificationMetrics = severityMetrics,
            HotspotDetectionMetrics = hotspotMetrics,
            SmellModelPath = Path.Combine(_config.ModelStoragePath, "smell_classifier.onnx"),
            SeverityModelPath = Path.Combine(_config.ModelStoragePath, "severity_classifier.onnx"),
            HotspotModelPath = Path.Combine(_config.ModelStoragePath, "hotspot_detector.onnx")
        };

        _logger.LogInformation("Model training completed in {Duration}", stopwatch.Elapsed);

        return result;
    }

    private async Task<ModelMetrics> TrainSmellClassificationModelAsync(IReadOnlyList<ArchitectureFeatureSet> trainingData, CancellationToken cancellationToken)
    {
        var data = PrepareSmellClassificationData(trainingData);
        var dataView = _mlContext.Data.LoadFromEnumerable(data);

        var split = _mlContext.Data.TrainTestSplit(dataView, testFraction: _config.SmellClassifier.ValidationSplit);

        var pipeline = _mlContext.Transforms.Conversion
            .MapValueToKey("Label")
            .Append(_mlContext.Transforms.Concatenate("Features",
                nameof(SmellClassificationData.LineCount),
                nameof(SmellClassificationData.CyclomaticComplexity),
                nameof(SmellClassificationData.MethodCount),
                nameof(SmellClassificationData.PropertyCount),
                nameof(SmellClassificationData.FanIn),
                nameof(SmellClassificationData.FanOut),
                nameof(SmellClassificationData.Instability),
                nameof(SmellClassificationData.PageRank),
                nameof(SmellClassificationData.BetweennessCentrality),
                nameof(SmellClassificationData.IsInCycle),
                nameof(SmellClassificationData.AvgMethodComplexity),
                nameof(SmellClassificationData.MaxMethodComplexity),
                nameof(SmellClassificationData.InterfaceCount),
                nameof(SmellClassificationData.AvgMethodLength),
                nameof(SmellClassificationData.UsesReflection),
                nameof(SmellClassificationData.IOOperationCount),
                nameof(SmellClassificationData.Layer),
                nameof(SmellClassificationData.MethodVerbDiversity),
                nameof(SmellClassificationData.DistanceFromMainSequence),
                nameof(SmellClassificationData.CommunitySize)))
            .Append(_mlContext.MulticlassClassification.Trainers.LightGbm(numberOfIterations: _config.SmellClassifier.MaxTrainingIterations, learningRate: _config.SmellClassifier.LearningRate))
            .Append(_mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

        _logger.LogDebug("Training smell classification model...");
        var model = pipeline.Fit(split.TrainSet);

        var predictions = model.Transform(split.TestSet);
        var metrics = _mlContext.MulticlassClassification.Evaluate(predictions);

        var modelPath = Path.Combine(_config.ModelStoragePath, "smell_classifier.zip");
        _mlContext.Model.Save(model, split.TrainSet.Schema, modelPath);

        var onnxPath = Path.Combine(_config.ModelStoragePath, "smell_classifier.onnx");
        await ExportToOnnxAsync(model, split.TrainSet, onnxPath, cancellationToken);

        return new ModelMetrics
        {
            Accuracy = metrics.MicroAccuracy,
            Precision = metrics.MacroAccuracy,
            Recall = metrics.MacroAccuracy,
            F1Score = CalculateF1Score(metrics.MacroAccuracy, metrics.MacroAccuracy),
            AucRoc = 0.0, // Multi-class doesn't have single AUC
            PerClassMetrics = new Dictionary<string, double>
            {
                ["MicroAccuracy"] = metrics.MicroAccuracy,
                ["MacroAccuracy"] = metrics.MacroAccuracy,
                ["LogLoss"] = metrics.LogLoss
            }
        };
    }

    private async Task<ModelMetrics> TrainSeverityClassificationModelAsync(IReadOnlyList<ArchitectureFeatureSet> trainingData, CancellationToken cancellationToken)
    {
        var data = PrepareSeverityClassificationData(trainingData);
        var dataView = _mlContext.Data.LoadFromEnumerable(data);

        var split = _mlContext.Data.TrainTestSplit(dataView,
            testFraction: _config.SeverityClassifier.ValidationSplit);

        var pipeline = _mlContext.Transforms.Conversion
            .MapValueToKey("Label")
            .Append(_mlContext.Transforms.Concatenate("Features",
                nameof(SeverityClassificationData.LineCount),
                nameof(SeverityClassificationData.CyclomaticComplexity),
                nameof(SeverityClassificationData.FanIn),
                nameof(SeverityClassificationData.FanOut),
                nameof(SeverityClassificationData.Instability),
                nameof(SeverityClassificationData.IsInCycle),
                nameof(SeverityClassificationData.CycleParticipationCount),
                nameof(SeverityClassificationData.HotspotRiskScore),
                nameof(SeverityClassificationData.PageRank),
                nameof(SeverityClassificationData.BetweennessCentrality),
                nameof(SeverityClassificationData.MethodCount),
                nameof(SeverityClassificationData.DistanceFromMainSequence),
                nameof(SeverityClassificationData.Layer),
                nameof(SeverityClassificationData.IsDomainLayer),
                nameof(SeverityClassificationData.MaxMethodComplexity)))
            .Append(_mlContext.MulticlassClassification.Trainers.SdcaMaximumEntropy(
                maximumNumberOfIterations: _config.SeverityClassifier.MaxTrainingIterations))
            .Append(_mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

        _logger.LogDebug("Training severity classification model...");
        var model = pipeline.Fit(split.TrainSet);

        var predictions = model.Transform(split.TestSet);
        var metrics = _mlContext.MulticlassClassification.Evaluate(predictions);

        var modelPath = Path.Combine(_config.ModelStoragePath, "severity_classifier.zip");
        _mlContext.Model.Save(model, split.TrainSet.Schema, modelPath);

        var onnxPath = Path.Combine(_config.ModelStoragePath, "severity_classifier.onnx");
        await ExportToOnnxAsync(model, split.TrainSet, onnxPath, cancellationToken);

        return new ModelMetrics
        {
            Accuracy = metrics.MicroAccuracy,
            Precision = metrics.MacroAccuracy,
            Recall = metrics.MacroAccuracy,
            F1Score = CalculateF1Score(metrics.MacroAccuracy, metrics.MacroAccuracy),
            AucRoc = 0.0,
            PerClassMetrics = new Dictionary<string, double>
            {
                ["MicroAccuracy"] = metrics.MicroAccuracy,
                ["MacroAccuracy"] = metrics.MacroAccuracy,
                ["LogLoss"] = metrics.LogLoss
            }
        };
    }

    private async Task<ModelMetrics> TrainHotspotDetectionModelAsync(IReadOnlyList<ArchitectureFeatureSet> trainingData, CancellationToken cancellationToken)
    {
        var data = PrepareHotspotDetectionData(trainingData);
        var dataView = _mlContext.Data.LoadFromEnumerable(data);

        var split = _mlContext.Data.TrainTestSplit(dataView, testFraction: 0.2);

        var pipeline = _mlContext.Transforms.Concatenate("Features",
                nameof(HotspotDetectionData.PageRank),
                nameof(HotspotDetectionData.BetweennessCentrality),
                nameof(HotspotDetectionData.ClosenessCentrality),
                nameof(HotspotDetectionData.FanIn),
                nameof(HotspotDetectionData.FanOut),
                nameof(HotspotDetectionData.Instability),
                nameof(HotspotDetectionData.CyclomaticComplexity),
                nameof(HotspotDetectionData.LineCount),
                nameof(HotspotDetectionData.MethodCount),
                nameof(HotspotDetectionData.IsInCycle),
                nameof(HotspotDetectionData.CycleParticipationCount),
                nameof(HotspotDetectionData.IsInStronglyConnectedComponent),
                nameof(HotspotDetectionData.DistanceFromMainSequence),
                nameof(HotspotDetectionData.Layer),
                nameof(HotspotDetectionData.CommunitySize))
            .Append(_mlContext.BinaryClassification.Trainers.FastTree(
                numberOfLeaves: 20,
                numberOfTrees: 100,
                minimumExampleCountPerLeaf: 10,
                learningRate: 0.2));

        _logger.LogDebug("Training hotspot detection model...");
        var model = pipeline.Fit(split.TrainSet);

        var predictions = model.Transform(split.TestSet);
        var metrics = _mlContext.BinaryClassification.Evaluate(predictions);

        var modelPath = Path.Combine(_config.ModelStoragePath, "hotspot_detector.zip");
        _mlContext.Model.Save(model, split.TrainSet.Schema, modelPath);

        var onnxPath = Path.Combine(_config.ModelStoragePath, "hotspot_detector.onnx");
        await ExportToOnnxAsync(model, split.TrainSet, onnxPath, cancellationToken);

        return new ModelMetrics
        {
            Accuracy = metrics.Accuracy,
            Precision = metrics.PositivePrecision,
            Recall = metrics.PositiveRecall,
            F1Score = metrics.F1Score,
            AucRoc = metrics.AreaUnderRocCurve,
            PerClassMetrics = new Dictionary<string, double>
            {
                ["AreaUnderRocCurve"] = metrics.AreaUnderRocCurve,
                ["AreaUnderPrecisionRecallCurve"] = metrics.AreaUnderPrecisionRecallCurve,
                ["Accuracy"] = metrics.Accuracy,
                ["PositivePrecision"] = metrics.PositivePrecision,
                ["PositiveRecall"] = metrics.PositiveRecall,
                ["NegativePrecision"] = metrics.NegativePrecision,
                ["NegativeRecall"] = metrics.NegativeRecall,
                ["F1Score"] = metrics.F1Score
            }
        };
    }

    public Task<MLInferenceResult> PredictAsync(ArchitectureFeatureSet features, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Use ML Inference Service for predictions");
    }

    private List<SmellClassificationData> PrepareSmellClassificationData(IReadOnlyList<ArchitectureFeatureSet> trainingData)
    {
        var data = new List<SmellClassificationData>();

        foreach (var featureSet in trainingData)
        {
            data.Add(new SmellClassificationData
            {
                LineCount = (float)featureSet.Features.GetValueOrDefault("LineCount"),
                CyclomaticComplexity = (float)featureSet.Features.GetValueOrDefault("CyclomaticComplexity"),
                MethodCount = (float)featureSet.Features.GetValueOrDefault("MethodCount"),
                PropertyCount = (float)featureSet.Features.GetValueOrDefault("PropertyCount"),
                FanIn = (float)featureSet.Features.GetValueOrDefault("FanIn"),
                FanOut = (float)featureSet.Features.GetValueOrDefault("FanOut"),
                Instability = (float)featureSet.Features.GetValueOrDefault("Instability"),
                PageRank = (float)featureSet.Features.GetValueOrDefault("PageRank"),
                BetweennessCentrality = (float)featureSet.Features.GetValueOrDefault("BetweennessCentrality"),
                IsInCycle = (float)featureSet.Features.GetValueOrDefault("IsInCycle"),
                AvgMethodComplexity = (float)featureSet.Features.GetValueOrDefault("AvgMethodComplexity"),
                MaxMethodComplexity = (float)featureSet.Features.GetValueOrDefault("MaxMethodComplexity"),
                InterfaceCount = (float)featureSet.Features.GetValueOrDefault("InterfaceCount"),
                AvgMethodLength = (float)featureSet.Features.GetValueOrDefault("AvgMethodLength"),
                UsesReflection = (float)featureSet.Features.GetValueOrDefault("UsesReflection"),
                IOOperationCount = (float)featureSet.Features.GetValueOrDefault("IOOperationCount"),
                Layer = (float)featureSet.Features.GetValueOrDefault("Layer"),
                MethodVerbDiversity = (float)featureSet.Features.GetValueOrDefault("MethodVerbDiversity"),
                DistanceFromMainSequence = (float)featureSet.Features.GetValueOrDefault("DistanceFromMainSequence"),
                CommunitySize = (float)featureSet.Features.GetValueOrDefault("CommunitySize"),
                Label = featureSet.Labels.FirstOrDefault() ?? "None"
            });
        }

        return data;
    }

    private List<SeverityClassificationData> PrepareSeverityClassificationData(IReadOnlyList<ArchitectureFeatureSet> trainingData)
    {
        var data = new List<SeverityClassificationData>();

        foreach (var featureSet in trainingData)
        {
            data.Add(new SeverityClassificationData
            {
                LineCount = (float)featureSet.Features.GetValueOrDefault("LineCount"),
                CyclomaticComplexity = (float)featureSet.Features.GetValueOrDefault("CyclomaticComplexity"),
                FanIn = (float)featureSet.Features.GetValueOrDefault("FanIn"),
                FanOut = (float)featureSet.Features.GetValueOrDefault("FanOut"),
                Instability = (float)featureSet.Features.GetValueOrDefault("Instability"),
                IsInCycle = (float)featureSet.Features.GetValueOrDefault("IsInCycle"),
                CycleParticipationCount = (float)featureSet.Features.GetValueOrDefault("CycleParticipationCount"),
                HotspotRiskScore = (float)featureSet.Features.GetValueOrDefault("HotspotRiskScore"),
                PageRank = (float)featureSet.Features.GetValueOrDefault("PageRank"),
                BetweennessCentrality = (float)featureSet.Features.GetValueOrDefault("BetweennessCentrality"),
                MethodCount = (float)featureSet.Features.GetValueOrDefault("MethodCount"),
                DistanceFromMainSequence = (float)featureSet.Features.GetValueOrDefault("DistanceFromMainSequence"),
                Layer = (float)featureSet.Features.GetValueOrDefault("Layer"),
                IsDomainLayer = (float)featureSet.Features.GetValueOrDefault("IsDomainLayer"),
                MaxMethodComplexity = (float)featureSet.Features.GetValueOrDefault("MaxMethodComplexity"),
                Label = "Medium" // Default label
            });
        }

        return data;
    }

    private List<HotspotDetectionData> PrepareHotspotDetectionData(IReadOnlyList<ArchitectureFeatureSet> trainingData)
    {
        var data = new List<HotspotDetectionData>();

        foreach (var featureSet in trainingData)
        {
            data.Add(new HotspotDetectionData
            {
                PageRank = (float)featureSet.Features.GetValueOrDefault("PageRank"),
                BetweennessCentrality = (float)featureSet.Features.GetValueOrDefault("BetweennessCentrality"),
                ClosenessCentrality = (float)featureSet.Features.GetValueOrDefault("ClosenessCentrality"),
                FanIn = (float)featureSet.Features.GetValueOrDefault("FanIn"),
                FanOut = (float)featureSet.Features.GetValueOrDefault("FanOut"),
                Instability = (float)featureSet.Features.GetValueOrDefault("Instability"),
                CyclomaticComplexity = (float)featureSet.Features.GetValueOrDefault("CyclomaticComplexity"),
                LineCount = (float)featureSet.Features.GetValueOrDefault("LineCount"),
                MethodCount = (float)featureSet.Features.GetValueOrDefault("MethodCount"),
                IsInCycle = (float)featureSet.Features.GetValueOrDefault("IsInCycle"),
                CycleParticipationCount = (float)featureSet.Features.GetValueOrDefault("CycleParticipationCount"),
                IsInStronglyConnectedComponent = (float)featureSet.Features.GetValueOrDefault("IsInStronglyConnectedComponent"),
                DistanceFromMainSequence = (float)featureSet.Features.GetValueOrDefault("DistanceFromMainSequence"),
                Layer = (float)featureSet.Features.GetValueOrDefault("Layer"),
                CommunitySize = (float)featureSet.Features.GetValueOrDefault("CommunitySize"),
                Label = featureSet.Features.GetValueOrDefault("IsHotspot") > 0.5
            });
        }

        return data;
    }

    private Task ExportToOnnxAsync(ITransformer model, IDataView schema, string onnxPath, CancellationToken cancellationToken)
    {
        try
        {
            using var fileStream = File.Create(onnxPath);
            _mlContext.Model.ConvertToOnnx(model, schema, fileStream);
            _logger.LogInformation("Model exported to ONNX: {Path}", onnxPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to export model to ONNX format");
        }

        return Task.CompletedTask;
    }

    private double CalculateF1Score(double precision, double recall)
    {
        if (precision + recall == 0) return 0;
        return 2 * (precision * recall) / (precision + recall);
    }
}