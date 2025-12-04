using ArchitectureReviewer.Core.Rules;

namespace ArchitectureReviewer.Core.Configuration;

/// <summary>
/// Configuration for rules engine
/// </summary>
public sealed class RulesConfiguration
{
    public required IReadOnlyList<LayerRule> LayerRules { get; init; }
    public required IReadOnlyList<CouplingRule> CouplingRules { get; init; }
    public required IReadOnlyList<NamingRule> NamingRules { get; init; }
    public required IReadOnlyList<CustomRule> CustomRules { get; init; }
    public required ThresholdConfiguration Thresholds { get; init; }
}