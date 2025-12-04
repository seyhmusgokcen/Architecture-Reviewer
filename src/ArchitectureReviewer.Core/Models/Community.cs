namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Community/module cluster
/// </summary>
public sealed class Community
{
    public required int CommunityId { get; init; }
    public required IReadOnlyList<string> NodeIds { get; init; }
    public required double Modularity { get; init; }
}
