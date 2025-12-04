using ArchitectureReviewer.Core.Models;
using Microsoft.CodeAnalysis;

namespace ArchitectureReviewer.Analysis.Interfaces;

public interface IMethodAnalyzer
{
    IReadOnlyList<MethodInfo> ExtractMethods(SyntaxNode root, SemanticModel semanticModel, CancellationToken cancellationToken);

    IReadOnlyList<PropertyInfo> ExtractProperties(SyntaxNode root, SemanticModel semanticModel, CancellationToken cancellationToken);
}