using ArchitectureReviewer.Core.Enums;

namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Architecture hotspot (high-risk area)
/// </summary>
public sealed class ArchitectureHotspot
{
    public required string NodeId { get; init; }
    public required string Name { get; init; }
    public required HotspotKind Kind { get; init; }
    public required double RiskScore { get; init; }
    public required string Reason { get; init; }
}