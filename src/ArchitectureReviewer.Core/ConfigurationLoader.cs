using System.Text.Json;
using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Rules;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.Core;

/// <summary>
/// Implementation of configuration loader
/// </summary>
public sealed class ConfigurationLoader : IConfigurationLoader
{
    private readonly ILogger<ConfigurationLoader> _logger;
    private readonly IValidator<ReviewerConfiguration> _validator;

    public ConfigurationLoader(ILogger<ConfigurationLoader> logger, IValidator<ReviewerConfiguration> validator)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
    }

    public async Task<ReviewerConfiguration> LoadAsync(string configPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(configPath))
        {
            throw new ArgumentException("Configuration path cannot be empty", nameof(configPath));
        }

        if (!File.Exists(configPath))
        {
            _logger.LogWarning("Configuration file not found at {Path}, using default configuration", configPath);
            return LoadDefault();
        }

        try
        {
            _logger.LogInformation("Loading configuration from {Path}", configPath);

            var json = await File.ReadAllTextAsync(configPath, cancellationToken);
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            };

            var configuration = JsonSerializer.Deserialize<ReviewerConfiguration>(json, options);

            if (configuration == null)
            {
                throw new InvalidOperationException("Failed to deserialize configuration");
            }

            var validationResult = _validator.Validate(configuration);
            if (!validationResult.IsValid)
            {
                var errors = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                throw new ValidationException($"Configuration validation failed: {errors}");
            }

            _logger.LogInformation("Configuration loaded and validated successfully");
            return configuration;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse configuration file");
            throw new InvalidOperationException($"Invalid configuration file format: {ex.Message}", ex);
        }
        catch (ValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load configuration");
            throw new InvalidOperationException($"Failed to load configuration: {ex.Message}", ex);
        }
    }

    public ReviewerConfiguration LoadDefault()
    {
        _logger.LogInformation("Loading default configuration");

        return new ReviewerConfiguration
        {
            Analysis = new AnalysisConfiguration
            {
                MaxConcurrentProjects = Environment.ProcessorCount,
                AnalyzeTests = false,
                AnalyzeGeneratedCode = false,
                ExcludedNamespaces = new[] { "System", "Microsoft" },
                ExcludedProjects = Array.Empty<string>(),
                MinimumTypeComplexity = 1,
                MinimumMethodComplexity = 1
            },
            Rules = new RulesConfiguration
            {
                LayerRules = CreateDefaultLayerRules(),
                CouplingRules = CreateDefaultCouplingRules(),
                NamingRules = CreateDefaultNamingRules(),
                CustomRules = Array.Empty<CustomRule>(),
                Thresholds = new ThresholdConfiguration
                {
                    MaxCyclomaticComplexity = 15,
                    MaxMethodLength = 50,
                    MaxClassLength = 500,
                    MaxParameterCount = 5,
                    MaxConstructorDependencies = 7,
                    MaxCouplingDensity = 0.3,
                    MinCohesion = 0.5,
                    MaxInheritanceDepth = 5,
                    MaxCycleDepth = 3
                }
            },
            MachineLearning = new MLConfiguration
            {
                EnableTraining = false,
                EnableInference = true,
                ModelStoragePath = "./models",
                SmellClassifier = new SmellClassifierConfig
                {
                    MaxTrainingIterations = 100,
                    LearningRate = 0.01,
                    BatchSize = 32,
                    ValidationSplit = 0.2,
                    Algorithm = "LightGbm"
                },
                SeverityClassifier = new SeverityClassifierConfig
                {
                    MaxTrainingIterations = 100,
                    LearningRate = 0.01,
                    BatchSize = 32,
                    ValidationSplit = 0.2,
                    Algorithm = "SdcaMaximumEntropy"
                },
                HotspotDetector = new HotspotDetectorConfig
                {
                    AnomalyThreshold = 0.85,
                    KNearestNeighbors = 5,
                    Algorithm = "RandomizedPca"
                }
            },
            Embeddings = new EmbeddingsConfiguration
            {
                VectorDimension = 384,
                IndexType = "HNSW",
                HNSW = new HNSWConfiguration
                {
                    M = 16,
                    EfConstruction = 200,
                    EfSearch = 50
                },
                StoragePath = "./embeddings",
                ChunkSize = 512,
                ChunkOverlap = 50
            },
            LLM = new LLMConfiguration
            {
                MockMode = true,
                MaxTokens = 2000,
                Temperature = 0.7,
                MaxRetries = 3,
                RetryDelayMs = 1000,
                TimeoutSeconds = 30,
                EnablePIIMasking = true,
                PIIPatterns = new[]
                {
                    @"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b", // Email
                    @"\b\d{3}-\d{2}-\d{4}\b", // SSN
                    @"\b\d{16}\b", // Credit card
                    @"\b(?:\d{1,3}\.){3}\d{1,3}\b" // IP address
                }
            },
            Logging = new LoggingConfiguration
            {
                MinimumLevel = "Information",
                WriteToFile = true,
                WriteToConsole = true,
                LogFilePath = "./logs/reviewer-.log",
                RetainedFileCountLimit = 7
            }
        };
    }

    public FluentValidation.Results.ValidationResult Validate(ReviewerConfiguration configuration)
    {
        return _validator.Validate(configuration);
    }

    private static IReadOnlyList<LayerRule> CreateDefaultLayerRules()
    {
        return new[]
        {
            new LayerRule
            {
                RuleId = "LR001",
                Name = "Domain Layer Independence",
                LayerName = "Domain",
                CanDependOn = Array.Empty<string>(),
                CannotDependOn = new[] { "Application", "Infrastructure", "Presentation" },
                NamespacePatterns = new[] { "*.Domain", "*.Domain.*" },
                ViolationSeverity = SeverityLevel.Critical
            },
            new LayerRule
            {
                RuleId = "LR002",
                Name = "Application Layer Dependencies",
                LayerName = "Application",
                CanDependOn = new[] { "Domain" },
                CannotDependOn = new[] { "Infrastructure", "Presentation" },
                NamespacePatterns = new[] { "*.Application", "*.Application.*" },
                ViolationSeverity = SeverityLevel.High
            },
            new LayerRule
            {
                RuleId = "LR003",
                Name = "Infrastructure Layer Dependencies",
                LayerName = "Infrastructure",
                CanDependOn = new[] { "Domain", "Application" },
                CannotDependOn = new[] { "Presentation" },
                NamespacePatterns = new[] { "*.Infrastructure", "*.Infrastructure.*" },
                ViolationSeverity = SeverityLevel.High
            },
            new LayerRule
            {
                RuleId = "LR004",
                Name = "Presentation Layer Can Depend On All",
                LayerName = "Presentation",
                CanDependOn = new[] { "Domain", "Application", "Infrastructure" },
                CannotDependOn = Array.Empty<string>(),
                NamespacePatterns = new[] { "*.Presentation", "*.API", "*.Web" },
                ViolationSeverity = SeverityLevel.Medium
            }
        };
    }

    private static IReadOnlyList<CouplingRule> CreateDefaultCouplingRules()
    {
        return new[]
        {
            new CouplingRule
            {
                RuleId = "CR001",
                Name = "Maximum Efferent Coupling",
                MaxEfferentCoupling = 10,
                MaxAfferentCoupling = int.MaxValue,
                MaxInstability = 1.0,
                Scope = "Type",
                ViolationSeverity = SeverityLevel.Medium
            },
            new CouplingRule
            {
                RuleId = "CR002",
                Name = "Maximum Afferent Coupling",
                MaxEfferentCoupling = int.MaxValue,
                MaxAfferentCoupling = 15,
                MaxInstability = 1.0,
                Scope = "Type",
                ViolationSeverity = SeverityLevel.Medium
            },
            new CouplingRule
            {
                RuleId = "CR003",
                Name = "Instability Threshold",
                MaxEfferentCoupling = int.MaxValue,
                MaxAfferentCoupling = int.MaxValue,
                MaxInstability = 0.7,
                Scope = "Namespace",
                ViolationSeverity = SeverityLevel.Low
            }
        };
    }

    private static IReadOnlyList<NamingRule> CreateDefaultNamingRules()
    {
        return new[]
        {
            new NamingRule
            {
                RuleId = "NR001",
                Name = "Interface Naming",
                Pattern = "^I[A-Z]",
                Target = "Interface",
                IsRegex = true,
                ViolationSeverity = SeverityLevel.Low
            },
            new NamingRule
            {
                RuleId = "NR002",
                Name = "Async Method Naming",
                Pattern = "Async$",
                Target = "AsyncMethod",
                IsRegex = true,
                ViolationSeverity = SeverityLevel.Low
            },
            new NamingRule
            {
                RuleId = "NR003",
                Name = "Test Class Naming",
                Pattern = "Tests?$",
                Target = "TestClass",
                IsRegex = true,
                ViolationSeverity = SeverityLevel.Info
            }
        };
    }
}