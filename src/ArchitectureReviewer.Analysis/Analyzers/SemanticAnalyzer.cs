using ArchitectureReviewer.Analysis.Interfaces;
using ArchitectureReviewer.Core.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace ArchitectureReviewer.Analysis.Analyzers;

public sealed class SemanticAnalyzer : ISemanticAnalyzer
{
    private readonly ILogger<SemanticAnalyzer> _logger;

    public SemanticAnalyzer(ILogger<SemanticAnalyzer> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public IReadOnlyList<SemanticContext> ExtractSemanticContexts(SyntaxNode root, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var contexts = new ConcurrentBag<SemanticContext>();

        var typeDeclarations = root.DescendantNodes().Where(n => n is ClassDeclarationSyntax or
                                                               InterfaceDeclarationSyntax or
                                                               StructDeclarationSyntax or
                                                               RecordDeclarationSyntax)
                                                     .ToList();

        foreach (var typeDecl in typeDeclarations)
        {
            if (cancellationToken.IsCancellationRequested) break;

            try
            {
                var context = ExtractTypeContext(
                    typeDecl, semanticModel, cancellationToken);

                if (context != null)
                {
                    contexts.Add(context);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to extract semantic context");
            }
        }

        var methodDeclarations = root.DescendantNodes()
            .OfType<MethodDeclarationSyntax>()
            .ToList();

        foreach (var methodDecl in methodDeclarations)
        {
            if (cancellationToken.IsCancellationRequested) break;

            try
            {
                var context = ExtractMethodContext(
                    methodDecl, semanticModel, cancellationToken);

                if (context != null)
                {
                    contexts.Add(context);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to extract method semantic context");
            }
        }

        return contexts.ToList();
    }

    private SemanticContext? ExtractTypeContext(SyntaxNode typeDecl, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var symbol = semanticModel.GetDeclaredSymbol(typeDecl, cancellationToken);

        if (symbol is not INamedTypeSymbol typeSymbol)
        {
            return null;
        }

        var symbolId = GetTypeId(typeSymbol);
        var usesReflection = DetectReflectionUsage(typeDecl);
        var usesDynamicDispatch = DetectDynamicDispatch(typeDecl, semanticModel);
        var asyncBoundaries = DetectAsyncBoundaries(typeDecl);
        var ioOperations = DetectIOOperations(typeDecl, semanticModel);

        return new SemanticContext
        {
            SymbolId = symbolId,
            UsesReflection = usesReflection,
            UsesDynamicDispatch = usesDynamicDispatch,
            AsyncBoundaries = asyncBoundaries,
            IOOperations = ioOperations
        };
    }

    private SemanticContext? ExtractMethodContext(MethodDeclarationSyntax methodDecl, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var symbol = semanticModel.GetDeclaredSymbol(methodDecl, cancellationToken);

        if (symbol is not IMethodSymbol methodSymbol)
        {
            return null;
        }

        var symbolId = GetMethodId(methodSymbol);
        var usesReflection = DetectReflectionUsage(methodDecl);
        var usesDynamicDispatch = DetectDynamicDispatch(methodDecl, semanticModel);
        var asyncBoundaries = DetectAsyncBoundaries(methodDecl);
        var ioOperations = DetectIOOperations(methodDecl, semanticModel);

        return new SemanticContext
        {
            SymbolId = symbolId,
            UsesReflection = usesReflection,
            UsesDynamicDispatch = usesDynamicDispatch,
            AsyncBoundaries = asyncBoundaries,
            IOOperations = ioOperations
        };
    }

    private static bool DetectReflectionUsage(SyntaxNode node)
    {
        var reflectionPatterns = new[]
        {
            "Type.GetType",
            "Assembly.Load",
            "Activator.CreateInstance",
            "MethodInfo.Invoke",
            "PropertyInfo.GetValue",
            "FieldInfo.GetValue",
            "typeof"
        };

        var nodeText = node.ToFullString();
        return reflectionPatterns.Any(pattern =>
            nodeText.Contains(pattern, StringComparison.Ordinal));
    }

    private static bool DetectDynamicDispatch(SyntaxNode node, SemanticModel semanticModel)
    {
        return node.DescendantNodes().Any(n =>
        {
            // Check syntax for dynamic keyword
            if (n is IdentifierNameSyntax identifier && identifier.Identifier.Text == "dynamic")
                return true;

            // Check if the semantic type is dynamic
            var typeInfo = semanticModel.GetTypeInfo(n);
            return typeInfo.Type?.Kind == SymbolKind.DynamicType;
        });
    }
    private static bool IsDynamicInvocation(InvocationExpressionSyntax invocation)
    {
        // Check if the expression being invoked contains "dynamic" anywhere
        return invocation.Expression.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(id => id.Identifier.Text == "dynamic");
    }

    private static IReadOnlyList<string> DetectAsyncBoundaries(SyntaxNode node)
    {
        var boundaries = new List<string>();

        var awaitExpressions = node.DescendantNodes()
            .OfType<AwaitExpressionSyntax>()
            .ToList();

        foreach (var await in awaitExpressions)
        {
            var location = await.GetLocation();
            boundaries.Add($"Line {location.GetLineSpan().StartLinePosition.Line}: {await.Expression}");
        }

        var taskRuns = node.DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .Where(i => i.ToString().Contains("Task.Run", StringComparison.Ordinal))
            .ToList();

        foreach (var taskRun in taskRuns)
        {
            var location = taskRun.GetLocation();
            boundaries.Add($"Line {location.GetLineSpan().StartLinePosition.Line}: Task.Run");
        }

        return boundaries;
    }

    private static IReadOnlyList<string> DetectIOOperations(
        SyntaxNode node,
        SemanticModel semanticModel)
    {
        var ioOperations = new List<string>();

        var ioNamespaces = new[]
        {
            "System.IO",
            "System.Net",
            "System.Data",
            "Microsoft.EntityFrameworkCore",
            "Dapper",
            "HttpClient"
        };

        var invocations = node.DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .ToList();

        foreach (var invocation in invocations)
        {
            var symbolInfo = semanticModel.GetSymbolInfo(invocation);
            var method = symbolInfo.Symbol as IMethodSymbol;

            if (method == null) continue;

            var containingNamespace = method.ContainingNamespace?.ToDisplayString();
            if (containingNamespace != null &&
                ioNamespaces.Any(ns => containingNamespace.StartsWith(ns, StringComparison.Ordinal)))
            {
                var location = invocation.GetLocation();
                ioOperations.Add($"Line {location.GetLineSpan().StartLinePosition.Line}: {method.Name}");
            }
        }

        var objectCreations = node.DescendantNodes()
            .OfType<ObjectCreationExpressionSyntax>()
            .ToList();

        foreach (var creation in objectCreations)
        {
            var symbolInfo = semanticModel.GetSymbolInfo(creation);
            var ctor = symbolInfo.Symbol as IMethodSymbol;

            if (ctor == null) continue;

            var containingNamespace = ctor.ContainingType?.ContainingNamespace?.ToDisplayString();
            if (containingNamespace != null &&
                ioNamespaces.Any(ns => containingNamespace.StartsWith(ns, StringComparison.Ordinal)))
            {
                var location = creation.GetLocation();
                ioOperations.Add($"Line {location.GetLineSpan().StartLinePosition.Line}: new {ctor.ContainingType?.Name}");
            }
        }

        return ioOperations;
    }

    private static string GetTypeId(ITypeSymbol typeSymbol)
    {
        return typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    private static string GetMethodId(IMethodSymbol methodSymbol)
    {
        var parameters = string.Join(",", methodSymbol.Parameters.Select(p => p.Type.ToDisplayString()));
        return $"{methodSymbol.ContainingType.ToDisplayString()}::{methodSymbol.Name}({parameters})";
    }
}