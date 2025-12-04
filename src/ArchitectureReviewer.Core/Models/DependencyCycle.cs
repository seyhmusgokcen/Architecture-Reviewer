namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Dependency cycle
/// </summary>
public sealed class DependencyCycle
{
    public required IReadOnlyList<string> Path { get; init; }
    public required int Depth { get; init; }
    public required double Severity { get; init; }
}