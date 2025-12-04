using ArchitectureReviewer.Core.Models;
using Microsoft.CodeAnalysis;

namespace ArchitectureReviewer.Analysis.Interfaces;

public interface IInvocationAnalyzer
{
    IReadOnlyList<InvocationInfo> ExtractInvocations(SyntaxNode root, SemanticModel semanticModel, CancellationToken cancellationToken);
}
