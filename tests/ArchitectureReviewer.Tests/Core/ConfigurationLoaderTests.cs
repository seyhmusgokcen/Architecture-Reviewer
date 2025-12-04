using ArchitectureReviewer.Core;
using ArchitectureReviewer.Core.Validators;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ArchitectureReviewer.Tests.Core;

public class ConfigurationLoaderTests
{
    private readonly ConfigurationLoader _loader;

    public ConfigurationLoaderTests()
    {
        var validator = new ReviewerConfigurationValidator();
        _loader = new ConfigurationLoader(NullLogger<ConfigurationLoader>.Instance, validator);
    }

    [Fact]
    public void LoadDefault_ShouldReturnValidConfiguration()
    {
        // Act
        var config = _loader.LoadDefault();

        // Assert
        config.Should().NotBeNull();
        config.Analysis.Should().NotBeNull();
        config.Rules.Should().NotBeNull();
        config.MachineLearning.Should().NotBeNull();
        config.Embeddings.Should().NotBeNull();
        config.LLM.Should().NotBeNull();
        config.Logging.Should().NotBeNull();
    }

    [Fact]
    public void LoadDefault_ShouldHaveValidLayerRules()
    {
        // Act
        var config = _loader.LoadDefault();

        // Assert
        config.Rules.LayerRules.Should().NotBeEmpty();
        config.Rules.LayerRules.Should().Contain(r => r.LayerName == "Domain");
        config.Rules.LayerRules.Should().Contain(r => r.LayerName == "Application");
        config.Rules.LayerRules.Should().Contain(r => r.LayerName == "Infrastructure");
    }

    [Fact]
    public void Validate_WithValidConfiguration_ShouldPass()
    {
        // Arrange
        var config = _loader.LoadDefault();

        // Act
        var result = _loader.Validate(config);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Validate_WithInvalidMaxConcurrentProjects_ShouldFail()
    {
        // Arrange
        var config = _loader.LoadDefault();
        var invalidConfig = config;
        invalidConfig.Analysis.MaxConcurrentProjects = -1;

        // Act
        var result = _loader.Validate(invalidConfig);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName.Contains("MaxConcurrentProjects"));
    }

    [Fact]
    public void Validate_WithInvalidVectorDimension_ShouldFail()
    {
        // Arrange
        var config = _loader.LoadDefault();
        var invalidConfig = config;
        invalidConfig.Embeddings.VectorDimension = 0;

        // Act
        var result = _loader.Validate(invalidConfig);

        // Assert
        result.IsValid.Should().BeFalse();
    }
}