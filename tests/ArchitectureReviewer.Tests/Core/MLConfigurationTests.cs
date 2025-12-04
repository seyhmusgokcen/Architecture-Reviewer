using ArchitectureReviewer.Core;
using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.Validators;
using Microsoft.Extensions.Logging.Abstractions;
using FluentAssertions;
using Xunit;

public class MLConfigurationTests
{
    [Fact]
    public void SmellClassifier_ShouldHaveValidDefaults()
    {
        // Arrange
        var config = new SmellClassifierConfig();

        // Assert
        config.MaxTrainingIterations.Should().BeGreaterThan(0);
        config.LearningRate.Should().BeGreaterThan(0);
        config.BatchSize.Should().BeGreaterThan(0);
        config.ValidationSplit.Should().BeInRange(0.0, 1.0);
        config.Algorithm.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void MLConfiguration_ShouldHaveValidModelPath()
    {
        // Arrange
        var loader = new ConfigurationLoader(NullLogger<ConfigurationLoader>.Instance, new ReviewerConfigurationValidator());
        var config = loader.LoadDefault();

        // Assert
        config.MachineLearning.ModelStoragePath.Should().NotBeNullOrEmpty();
    }
}