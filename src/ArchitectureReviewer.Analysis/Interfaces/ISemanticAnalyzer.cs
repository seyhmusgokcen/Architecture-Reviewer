using ArchitectureReviewer.Core.Models;
using Microsoft.CodeAnalysis;

namespace ArchitectureReviewer.Analysis.Interfaces;

public interface ISemanticAnalyzer
{
    IReadOnlyList<SemanticContext> ExtractSemanticContexts(SyntaxNode root, SemanticModel semanticModel, CancellationToken cancellationToken);
}
