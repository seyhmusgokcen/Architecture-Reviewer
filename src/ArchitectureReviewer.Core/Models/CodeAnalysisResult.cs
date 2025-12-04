using System.Reflection;

namespace ArchitectureReviewer.Core.Models;

/// <summary>
/// Result of Roslyn code analysis
/// </summary>
public sealed class CodeAnalysisResult
{
    public required IReadOnlyList<TypeInfo> Types { get; init; }
    public required IReadOnlyList<MethodInfo> Methods { get; init; }
    public required IReadOnlyList<PropertyInfo> Properties { get; init; }
    public required IReadOnlyList<InvocationInfo> Invocations { get; init; }
    public required IReadOnlyList<InheritanceRelation> InheritanceRelations { get; init; }
    public required IReadOnlyList<DependencyRelation> Dependencies { get; init; }
    public required IReadOnlyDictionary<string, SemanticContext> SemanticContexts { get; init; }
}