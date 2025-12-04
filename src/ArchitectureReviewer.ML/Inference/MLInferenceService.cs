using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using ArchitectureReviewer.ML.Models;
using Microsoft.Extensions.Logging;
using Microsoft.ML;

namespace ArchitectureReviewer.ML.Inference;

/// <summary>
/// Service for running inference on trained ML models
/// </summary>
public sealed class MLInferenceService
{
    private readonly ILogger<MLInferenceService> _logger;
    private readonly MLConfiguration _config;
    private readonly MLContext _mlContext;
    private ITransformer? _smellModel;
    private ITransformer? _severityModel;
    private ITransformer? _hotspotModel;

    public MLInferenceService(ILogger<MLInferenceService> logger, MLConfiguration config)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _mlContext = new MLContext(seed: 42);
    }

    public MLInferenceResult Predict(IReadOnlyList<ArchitectureFeatureSet> featureSets, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Running ML inference on {Count} components", featureSets.Count);

        EnsureModelsLoaded(cancellationToken);

        var smellPredictions = PredictSmells(featureSets);
        var severityPredictions = PredictSeverities(featureSets);
        var hotspotPredictions = PredictHotspots(featureSets);

        return new MLInferenceResult
        {
            SmellPredictions = smellPredictions,
            SeverityPredictions = severityPredictions,
            HotspotPredictions = hotspotPredictions
        };
    }

    private void EnsureModelsLoaded(CancellationToken cancellationToken)
    {
        if (_smellModel == null)
        {
            var smellModelPath = Path.Combine(_config.ModelStoragePath, "smell_classifier.zip");
            if (File.Exists(smellModelPath))
            {
                _smellModel = _mlContext.Model.Load(smellModelPath, out _);
                _logger.LogInformation("Loaded smell classification model");
            }
            else
            {
                _logger.LogWarning("Smell classification model not found at {Path}", smellModelPath);
            }
        }

        if (_severityModel == null)
        {
            var severityModelPath = Path.Combine(_config.ModelStoragePath, "severity_classifier.zip");
            if (File.Exists(severityModelPath))
            {
                _severityModel = _mlContext.Model.Load(severityModelPath, out _);
                _logger.LogInformation("Loaded severity classification model");
            }
            else
            {
                _logger.LogWarning("Severity classification model not found at {Path}", severityModelPath);
            }
        }

        if (_hotspotModel == null)
        {
            var hotspotModelPath = Path.Combine(_config.ModelStoragePath, "hotspot_detector.zip");
            if (File.Exists(hotspotModelPath))
            {
                _hotspotModel = _mlContext.Model.Load(hotspotModelPath, out _);
                _logger.LogInformation("Loaded hotspot detection model");
            }
            else
            {
                _logger.LogWarning("Hotspot detection model not found at {Path}", hotspotModelPath);
            }
        }
    }

    private IReadOnlyList<SmellPrediction> PredictSmells(IReadOnlyList<ArchitectureFeatureSet> featureSets)
    {
        if (_smellModel == null)
        {
            _logger.LogWarning("Smell model not loaded, returning empty predictions");
            return Array.Empty<SmellPrediction>();
        }

        var predictions = new List<SmellPrediction>();
        var predictionEngine = _mlContext.Model.CreatePredictionEngine<SmellClassificationData, SmellClassificationPrediction>(_smellModel);

        foreach (var featureSet in featureSets)
        {
            var input = new SmellClassificationData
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
                CommunitySize = (float)featureSet.Features.GetValueOrDefault("CommunitySize")
            };

            var prediction = predictionEngine.Predict(input);

            var predictedSmells = new List<SmellType>();
            var confidences = new Dictionary<SmellType, double>();

            if (!string.IsNullOrEmpty(prediction.PredictedSmell))
            {
                if (Enum.TryParse<SmellType>(prediction.PredictedSmell, out var smellType))
                {
                    predictedSmells.Add(smellType);
                    confidences[smellType] = prediction.Scores.Max();
                }
            }

            predictions.Add(new SmellPrediction
            {
                ComponentId = featureSet.ComponentId,
                PredictedSmells = predictedSmells,
                Confidences = confidences
            });
        }

        return predictions;
    }

    private IReadOnlyList<SeverityPrediction> PredictSeverities(IReadOnlyList<ArchitectureFeatureSet> featureSets)
    {
        if (_severityModel == null)
        {
            _logger.LogWarning("Severity model not loaded, returning empty predictions");
            return Array.Empty<SeverityPrediction>();
        }

        var predictions = new List<SeverityPrediction>();
        var predictionEngine = _mlContext.Model.CreatePredictionEngine<SeverityClassificationData, SeverityClassificationPrediction>(_severityModel);

        foreach (var featureSet in featureSets)
        {
            var input = new SeverityClassificationData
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
                MaxMethodComplexity = (float)featureSet.Features.GetValueOrDefault("MaxMethodComplexity")
            };

            var prediction = predictionEngine.Predict(input);

            var severityLevel = SeverityLevel.Medium;
            if (Enum.TryParse<SeverityLevel>(prediction.PredictedSeverity, out var parsedSeverity))
            {
                severityLevel = parsedSeverity;
            }

            var isAnomaly = prediction.Scores.Max() < 0.5;

            predictions.Add(new SeverityPrediction
            {
                ComponentId = featureSet.ComponentId,
                PredictedSeverity = severityLevel,
                Confidence = prediction.Scores.Max(),
                IsAnomaly = isAnomaly
            });
        }

        return predictions;
    }

    private IReadOnlyList<HotspotPrediction> PredictHotspots(IReadOnlyList<ArchitectureFeatureSet> featureSets)
    {
        if (_hotspotModel == null)
        {
            _logger.LogWarning("Hotspot model not loaded, returning empty predictions");
            return Array.Empty<HotspotPrediction>();
        }

        var predictions = new List<HotspotPrediction>();
        var predictionEngine = _mlContext.Model.CreatePredictionEngine<HotspotDetectionData, HotspotDetectionPrediction>(_hotspotModel);

        foreach (var featureSet in featureSets)
        {
            var input = new HotspotDetectionData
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
                CommunitySize = (float)featureSet.Features.GetValueOrDefault("CommunitySize")
            };

            var prediction = predictionEngine.Predict(input);

            var riskFactors = new List<string>();
            if (input.PageRank > 0.01) riskFactors.Add("High PageRank");
            if (input.BetweennessCentrality > 0.1) riskFactors.Add("High Betweenness");
            if (input.FanIn > 10) riskFactors.Add("High Fan-In");
            if (input.IsInCycle > 0) riskFactors.Add("In Cycle");

            predictions.Add(new HotspotPrediction
            {
                ComponentId = featureSet.ComponentId,
                IsHotspot = prediction.IsHotspot,
                RiskScore = prediction.Probability * 100,
                RiskFactors = riskFactors
            });
        }

        return predictions;
    }
}