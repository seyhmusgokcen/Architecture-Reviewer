namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Information about a method invocation
/// </summary>
public sealed class InvocationInfo
{
    public required string InvocationId { get; init; }
    public required string CallerMethodId { get; init; }
    public required string CalleeMethodId { get; init; }
    public required bool IsExtensionMethod { get; init; }
    public required bool IsAsync { get; init; }
    public required int ArgumentCount { get; init; }
}