namespace ArchitectureReviewer.Core.Configuration;

/// <summary>
/// Threshold configuration for metrics
/// </summary>
public sealed class ThresholdConfiguration
{
    public int MaxCyclomaticComplexity { get; set; } = 15;
    public int MaxMethodLength { get; set; } = 50;
    public int MaxClassLength { get; set; } = 500;
    public int MaxParameterCount { get; set; } = 5;
    public int MaxConstructorDependencies { get; set; } = 7;
    public double MaxCouplingDensity { get; set; } = 0.3;
    public double MinCohesion { get; set; } = 0.5;
    public int MaxInheritanceDepth { get; set; } = 5;
    public int MaxCycleDepth { get; set; } = 3;
}