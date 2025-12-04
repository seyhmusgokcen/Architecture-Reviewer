using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.Validators;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;

namespace ArchitectureReviewer.Core.DependencyInjection;

/// <summary>
/// Extension methods for configuring core services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds core architecture reviewer services to the DI container
    /// </summary>
    public static IServiceCollection AddArchitectureReviewerCore(
        this IServiceCollection services,
        ReviewerConfiguration configuration)
    {
        if (services == null) throw new ArgumentNullException(nameof(services));
        if (configuration == null) throw new ArgumentNullException(nameof(configuration));

        services.AddSingleton(configuration);
        services.AddSingleton(configuration.Analysis);
        services.AddSingleton(configuration.Rules);
        services.AddSingleton(configuration.MachineLearning);
        services.AddSingleton(configuration.Embeddings);
        services.AddSingleton(configuration.LLM);
        services.AddSingleton(configuration.Logging);

        services.AddSingleton<IValidator<ReviewerConfiguration>, ReviewerConfigurationValidator>();
        services.AddSingleton<IConfigurationLoader, ConfigurationLoader>();

        services.AddLogging(builder =>
        {
            ConfigureLogging(builder, configuration.Logging);
        });

        return services;
    }

    /// <summary>
    /// Adds core services with configuration from file
    /// </summary>
    public static async Task<IServiceCollection> AddArchitectureReviewerCoreAsync(this IServiceCollection services, string configPath)
    {
        if (services == null) throw new ArgumentNullException(nameof(services));

        var tempProvider = services.BuildServiceProvider();
        var loggerFactory = tempProvider.GetRequiredService<ILoggerFactory>();

        // Change this line to use the generic version
        var logger = loggerFactory.CreateLogger<ConfigurationLoader>();

        var validator = new ReviewerConfigurationValidator();
        var configLoader = new ConfigurationLoader(logger, validator);

        ReviewerConfiguration configuration;
        if (File.Exists(configPath))
        {
            configuration = await configLoader.LoadAsync(configPath);
        }
        else
        {
            logger.LogWarning("Configuration file not found, using defaults");
            configuration = configLoader.LoadDefault();
        }

        return services.AddArchitectureReviewerCore(configuration);
    }

    /// <summary>
    /// Adds core services with default configuration
    /// </summary>
    public static IServiceCollection AddArchitectureReviewerCoreWithDefaults(this IServiceCollection services)
    {
        if (services == null) throw new ArgumentNullException(nameof(services));

        var tempProvider = services.BuildServiceProvider();
        var loggerFactory = tempProvider.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger<ConfigurationLoader>();

        var validator = new ReviewerConfigurationValidator();
        var configLoader = new ConfigurationLoader(logger, validator);
        var configuration = configLoader.LoadDefault();

        return services.AddArchitectureReviewerCore(configuration);
    }

    private static void ConfigureLogging(ILoggingBuilder builder, LoggingConfiguration config)
    {
        var logLevel = ParseLogLevel(config.MinimumLevel);

        var loggerConfig = new LoggerConfiguration()
            .MinimumLevel.Is(ConvertToSerilogLevel(logLevel));

        if (config.WriteToConsole)
        {
            loggerConfig.WriteTo.Console(
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}");
        }

        if (config.WriteToFile)
        {
            loggerConfig.WriteTo.File(
                config.LogFilePath,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: config.RetainedFileCountLimit,
                outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} {Level:u3}] {Message:lj}{NewLine}{Exception}");
        }

        Log.Logger = loggerConfig.CreateLogger();
        builder.ClearProviders();
        builder.AddSerilog(Log.Logger, dispose: true);
        builder.SetMinimumLevel(logLevel);
    }

    private static LogLevel ParseLogLevel(string level)
    {
        return level.ToLowerInvariant() switch
        {
            "verbose" or "trace" => LogLevel.Trace,
            "debug" => LogLevel.Debug,
            "information" or "info" => LogLevel.Information,
            "warning" or "warn" => LogLevel.Warning,
            "error" => LogLevel.Error,
            "fatal" or "critical" => LogLevel.Critical,
            _ => LogLevel.Information
        };
    }

    private static LogEventLevel ConvertToSerilogLevel(LogLevel level)
    {
        return level switch
        {
            LogLevel.Trace => LogEventLevel.Verbose,
            LogLevel.Debug => LogEventLevel.Debug,
            LogLevel.Information => LogEventLevel.Information,
            LogLevel.Warning => LogEventLevel.Warning,
            LogLevel.Error => LogEventLevel.Error,
            LogLevel.Critical => LogEventLevel.Fatal,
            _ => LogEventLevel.Information
        };
    }
}