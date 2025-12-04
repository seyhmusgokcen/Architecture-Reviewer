using ArchitectureReviewer.Core.Models;
using Microsoft.CodeAnalysis;

namespace ArchitectureReviewer.Analysis.Interfaces;

public interface ITypeAnalyzer
{
    IReadOnlyList<Core.Models.TypeInfo> ExtractTypes(SyntaxNode root, SemanticModel semanticModel, string projectId, CancellationToken cancellationToken);

    IReadOnlyList<InheritanceRelation> ExtractInheritance(INamedTypeSymbol typeSymbol, string typeId);

    IReadOnlyList<DependencyRelation> ExtractDependencies(INamedTypeSymbol typeSymbol, string typeId);

    bool IsTypeDeclaration(SyntaxNode node);
}