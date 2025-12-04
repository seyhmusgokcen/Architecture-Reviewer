using ArchitectureReviewer.Core.Configuration;

namespace ArchitectureReviewer.Core.Abstractions;

/// <summary>
/// Service for loading and validating configuration
/// </summary>
public interface IConfigurationLoader
{
    /// <summary>
    /// Loads configuration from JSON file
    /// </summary>
    Task<ReviewerConfiguration> LoadAsync(string configPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads default configuration
    /// </summary>
    ReviewerConfiguration LoadDefault();

    /// <summary>
    /// Validates configuration
    /// </summary>
    FluentValidation.Results.ValidationResult Validate(ReviewerConfiguration configuration);
}