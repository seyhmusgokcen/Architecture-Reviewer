namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Location in source code
/// </summary>
public sealed class Location
{
    public required string FilePath { get; init; }
    public required int StartLine { get; init; }
    public required int EndLine { get; init; }
    public required int StartColumn { get; init; }
    public required int EndColumn { get; init; }
}