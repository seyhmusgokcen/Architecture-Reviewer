using ArchitectureReviewer.Analysis.Interfaces;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.Analysis.Analyzers;

public sealed class MethodAnalyzer : IMethodAnalyzer
{
    private readonly ILogger<MethodAnalyzer> _logger;

    public MethodAnalyzer(ILogger<MethodAnalyzer> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public IReadOnlyList<MethodInfo> ExtractMethods(SyntaxNode root, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var methods = new List<Core.Models.MethodInfo>();

        var methodDeclarations = root.DescendantNodes()
            .OfType<MethodDeclarationSyntax>()
            .ToList();

        foreach (var methodDecl in methodDeclarations)
        {
            if (cancellationToken.IsCancellationRequested) break;

            try
            {
                var methodInfo = ExtractMethodInfo(
                    methodDecl, semanticModel, cancellationToken);

                if (methodInfo != null)
                {
                    methods.Add(methodInfo);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to extract method info");
            }
        }

        return methods;
    }

    public IReadOnlyList<PropertyInfo> ExtractProperties(SyntaxNode root, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var properties = new List<Core.Models.PropertyInfo>();

        var propertyDeclarations = root.DescendantNodes()
            .OfType<PropertyDeclarationSyntax>()
            .ToList();

        foreach (var propDecl in propertyDeclarations)
        {
            if (cancellationToken.IsCancellationRequested) break;

            try
            {
                var propertyInfo = ExtractPropertyInfo(
                    propDecl, semanticModel, cancellationToken);

                if (propertyInfo != null)
                {
                    properties.Add(propertyInfo);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to extract property info");
            }
        }

        return properties;
    }

    private MethodInfo? ExtractMethodInfo(MethodDeclarationSyntax methodDecl, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var symbol = semanticModel.GetDeclaredSymbol(methodDecl, cancellationToken);

        if (symbol is not IMethodSymbol methodSymbol)
        {
            return null;
        }

        var containingType = methodSymbol.ContainingType;
        if (containingType == null) return null;

        var methodId = GetMethodId(methodSymbol);
        var typeId = GetTypeId(containingType);

        var complexity = CalculateMethodComplexity(methodDecl);
        var lineCount = methodDecl.GetLocation().GetLineSpan().EndLinePosition.Line - methodDecl.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

        var parameters = methodSymbol.Parameters
            .Select(p => new Core.Models.ParameterInfo
            {
                Name = p.Name,
                Type = p.Type.ToDisplayString(),
                IsOptional = p.IsOptional,
                HasDefaultValue = p.HasExplicitDefaultValue
            })
            .ToList();

        return new Core.Models.MethodInfo
        {
            MethodId = methodId,
            Name = methodSymbol.Name,
            TypeId = typeId,
            Accessibility = MapAccessibility(methodSymbol.DeclaredAccessibility),
            IsAsync = methodSymbol.IsAsync,
            IsStatic = methodSymbol.IsStatic,
            IsVirtual = methodSymbol.IsVirtual,
            IsOverride = methodSymbol.IsOverride,
            ParameterCount = methodSymbol.Parameters.Length,
            Parameters = parameters,
            ReturnType = methodSymbol.ReturnType.ToDisplayString(),
            CyclomaticComplexity = complexity,
            LineCount = lineCount
        };
    }

    private PropertyInfo? ExtractPropertyInfo(PropertyDeclarationSyntax propDecl, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var symbol = semanticModel.GetDeclaredSymbol(propDecl, cancellationToken);

        if (symbol is not IPropertySymbol propertySymbol)
        {
            return null;
        }

        var containingType = propertySymbol.ContainingType;
        if (containingType == null) return null;

        var propertyId = GetPropertyId(propertySymbol);
        var typeId = GetTypeId(containingType);

        bool isAutoProperty = propDecl.AccessorList?.Accessors
            .All(a => a.Body == null && a.ExpressionBody == null) ?? false;

        return new Core.Models.PropertyInfo
        {
            PropertyId = propertyId,
            Name = propertySymbol.Name,
            TypeId = typeId,
            PropertyType = propertySymbol.Type.ToDisplayString(),
            Accessibility = MapAccessibility(propertySymbol.DeclaredAccessibility),
            HasGetter = propertySymbol.GetMethod != null,
            HasSetter = propertySymbol.SetMethod != null,
            IsAutoProperty = isAutoProperty
        };
    }

    private static string GetMethodId(IMethodSymbol methodSymbol)
    {
        var parameters = string.Join(",", methodSymbol.Parameters.Select(p => p.Type.ToDisplayString()));
        return $"{methodSymbol.ContainingType.ToDisplayString()}::{methodSymbol.Name}({parameters})";
    }

    private static string GetPropertyId(IPropertySymbol propertySymbol)
    {
        return $"{propertySymbol.ContainingType.ToDisplayString()}::{propertySymbol.Name}";
    }

    private static string GetTypeId(ITypeSymbol typeSymbol)
    {
        return typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    private static AccessModifier MapAccessibility(Accessibility accessibility)
    {
        return accessibility switch
        {
            Accessibility.Public => AccessModifier.Public,
            Accessibility.Private => AccessModifier.Private,
            Accessibility.Protected => AccessModifier.Protected,
            Accessibility.Internal => AccessModifier.Internal,
            Accessibility.ProtectedOrInternal => AccessModifier.ProtectedInternal,
            Accessibility.ProtectedAndInternal => AccessModifier.PrivateProtected,
            _ => AccessModifier.Private
        };
    }

    private static int CalculateMethodComplexity(MethodDeclarationSyntax method)
    {
        int complexity = 1;

        var body = method.Body ?? (SyntaxNode?)method.ExpressionBody;
        if (body == null) return complexity;

        var descendants = body.DescendantNodes().ToList();

        complexity += descendants.OfType<IfStatementSyntax>().Count();
        complexity += descendants.OfType<WhileStatementSyntax>().Count();
        complexity += descendants.OfType<ForStatementSyntax>().Count();
        complexity += descendants.OfType<ForEachStatementSyntax>().Count();
        complexity += descendants.OfType<CaseSwitchLabelSyntax>().Count();
        complexity += descendants.OfType<CatchClauseSyntax>().Count();
        complexity += descendants.OfType<ConditionalExpressionSyntax>().Count();
        complexity += descendants.OfType<BinaryExpressionSyntax>().Count(b => b.IsKind(SyntaxKind.LogicalAndExpression) || b.IsKind(SyntaxKind.LogicalOrExpression));

        return complexity;
    }
}