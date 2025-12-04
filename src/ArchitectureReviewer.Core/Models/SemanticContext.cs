namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Semantic context for a symbol
/// </summary>
public sealed class SemanticContext
{
    public required string SymbolId { get; init; }
    public required bool UsesReflection { get; init; }
    public required bool UsesDynamicDispatch { get; init; }
    public required IReadOnlyList<string> AsyncBoundaries { get; init; }
    public required IReadOnlyList<string> IOOperations { get; init; }
}