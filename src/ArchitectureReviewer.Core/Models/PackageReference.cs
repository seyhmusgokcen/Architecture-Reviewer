namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// NuGet package reference
/// </summary>
public sealed class PackageReference
{
    public required string Name { get; init; }
    public required string Version { get; init; }
}