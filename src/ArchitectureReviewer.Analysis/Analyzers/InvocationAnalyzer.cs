using ArchitectureReviewer.Analysis.Interfaces;
using ArchitectureReviewer.Core.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.Analysis.Analyzers;

public sealed class InvocationAnalyzer : IInvocationAnalyzer
{
    private readonly ILogger<InvocationAnalyzer> _logger;
    private int _invocationCounter = 0;

    public InvocationAnalyzer(ILogger<InvocationAnalyzer> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public IReadOnlyList<InvocationInfo> ExtractInvocations(SyntaxNode root, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var invocations = new List<InvocationInfo>();

        var invocationExpressions = root.DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .ToList();

        foreach (var invocation in invocationExpressions)
        {
            if (cancellationToken.IsCancellationRequested) break;

            try
            {
                var invocationInfo = ExtractInvocationInfo(
                    invocation, semanticModel, cancellationToken);

                if (invocationInfo != null)
                {
                    invocations.Add(invocationInfo);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to extract invocation info");
            }
        }

        return invocations;
    }

    private InvocationInfo? ExtractInvocationInfo(InvocationExpressionSyntax invocation, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var symbolInfo = semanticModel.GetSymbolInfo(invocation, cancellationToken);
        var targetMethod = symbolInfo.Symbol as IMethodSymbol;

        if (targetMethod == null) return null;

        var callerMethod = GetContainingMethod(invocation, semanticModel, cancellationToken);
        if (callerMethod == null) return null;

        var callerId = GetMethodId(callerMethod);
        var calleeId = GetMethodId(targetMethod);

        var isExtensionMethod = targetMethod.IsExtensionMethod;
        var isAsync = IsAsyncInvocation(invocation);
        var argumentCount = invocation.ArgumentList?.Arguments.Count ?? 0;

        var invocationId = $"INV{Interlocked.Increment(ref _invocationCounter)}";

        return new InvocationInfo
        {
            InvocationId = invocationId,
            CallerMethodId = callerId,
            CalleeMethodId = calleeId,
            IsExtensionMethod = isExtensionMethod,
            IsAsync = isAsync,
            ArgumentCount = argumentCount
        };
    }

    private static IMethodSymbol? GetContainingMethod(SyntaxNode node, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var current = node.Parent;

        while (current != null)
        {
            if (current is MethodDeclarationSyntax or
                ConstructorDeclarationSyntax or
                AccessorDeclarationSyntax or
                AnonymousFunctionExpressionSyntax or
                LocalFunctionStatementSyntax)
            {
                var symbol = semanticModel.GetDeclaredSymbol(current, cancellationToken);
                if (symbol is IMethodSymbol methodSymbol)
                {
                    return methodSymbol;
                }
            }

            current = current.Parent;
        }

        return null;
    }

    private static bool IsAsyncInvocation(InvocationExpressionSyntax invocation)
    {
        var parent = invocation.Parent;

        while (parent != null)
        {
            if (parent is AwaitExpressionSyntax)
            {
                return true;
            }

            if (parent is StatementSyntax)
            {
                break;
            }

            parent = parent.Parent;
        }

        return false;
    }

    private static string GetMethodId(IMethodSymbol methodSymbol)
    {
        var parameters = string.Join(",", methodSymbol.Parameters.Select(p => p.Type.ToDisplayString()));
        return $"{methodSymbol.ContainingType.ToDisplayString()}::{methodSymbol.Name}({parameters})";
    }
}