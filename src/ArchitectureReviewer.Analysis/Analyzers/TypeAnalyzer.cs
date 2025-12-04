using System.Collections.Concurrent;
using ArchitectureReviewer.Analysis.Interfaces;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.Analysis.Analyzers;

public sealed class TypeAnalyzer : ITypeAnalyzer
{
    private readonly ILogger<TypeAnalyzer> _logger;

    public TypeAnalyzer(ILogger<TypeAnalyzer> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public IReadOnlyList<Core.Models.TypeInfo> ExtractTypes(SyntaxNode root, SemanticModel semanticModel, string projectId, CancellationToken cancellationToken)
    {
        var types = new List<Core.Models.TypeInfo>();

        var typeDeclarations = root.DescendantNodes().Where(IsTypeDeclaration).ToList();

        foreach (var typeDecl in typeDeclarations)
        {
            if (cancellationToken.IsCancellationRequested) break;

            try
            {
                var typeInfo = ExtractTypeInfo(typeDecl, semanticModel, projectId, cancellationToken);

                if (typeInfo != null)
                {
                    types.Add(typeInfo);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to extract type info for node");
            }
        }

        return types;
    }

    private Core.Models.TypeInfo? ExtractTypeInfo(SyntaxNode node, SemanticModel semanticModel, string projectId, CancellationToken cancellationToken)
    {
        var symbol = semanticModel.GetDeclaredSymbol(node, cancellationToken);

        if (symbol is not INamedTypeSymbol typeSymbol)
        {
            return null;
        }

        var typeId = GetTypeId(typeSymbol);
        var complexity = CalculateCyclomaticComplexity(node);
        var lineCount = node.GetLocation().GetLineSpan().EndLinePosition.Line - node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

        return new Core.Models.TypeInfo
        {
            TypeId = typeId,
            FullName = typeSymbol.ToDisplayString(),
            Namespace = typeSymbol.ContainingNamespace?.ToDisplayString() ?? string.Empty,
            ProjectId = projectId,
            Kind = MapTypeKind(typeSymbol),
            Accessibility = MapAccessibility(typeSymbol.DeclaredAccessibility),
            IsAbstract = typeSymbol.IsAbstract,
            IsSealed = typeSymbol.IsSealed,
            IsStatic = typeSymbol.IsStatic,
            IsGeneric = typeSymbol.IsGenericType,
            GenericParameters = typeSymbol.TypeParameters.Select(tp => tp.Name).ToList(),
            Interfaces = typeSymbol.Interfaces.Select(i => i.ToDisplayString()).ToList(),
            BaseType = typeSymbol.BaseType?.ToDisplayString(),
            Attributes = ExtractAttributes(typeSymbol),
            LineCount = lineCount,
            CyclomaticComplexity = complexity,
            Layer = "Domain"
        };
    }

    public IReadOnlyList<InheritanceRelation> ExtractInheritance(INamedTypeSymbol typeSymbol, string typeId)
    {
        var relations = new List<InheritanceRelation>();

        if (typeSymbol.BaseType != null &&
            typeSymbol.BaseType.SpecialType != SpecialType.System_Object)
        {
            relations.Add(new InheritanceRelation
            {
                DerivedTypeId = typeId,
                BaseTypeId = GetTypeId(typeSymbol.BaseType),
                Kind = InheritanceKind.ClassInheritance
            });
        }

        foreach (var interfaceType in typeSymbol.Interfaces)
        {
            relations.Add(new InheritanceRelation
            {
                DerivedTypeId = typeId,
                BaseTypeId = GetTypeId(interfaceType),
                Kind = InheritanceKind.InterfaceImplementation
            });
        }

        return relations;
    }

    public IReadOnlyList<DependencyRelation> ExtractDependencies(INamedTypeSymbol typeSymbol, string typeId)
    {
        var dependencies = new ConcurrentBag<DependencyRelation>();

        foreach (var member in typeSymbol.GetMembers())
        {
            if (member is IFieldSymbol field)
            {
                AddDependency(dependencies, typeId, field.Type, DependencyKind.FieldReference);
            }
            else if (member is IPropertySymbol property)
            {
                AddDependency(dependencies, typeId, property.Type, DependencyKind.PropertyReference);
            }
            else if (member is IMethodSymbol method)
            {
                AddDependency(dependencies, typeId, method.ReturnType, DependencyKind.ReturnType);

                foreach (var parameter in method.Parameters)
                {
                    AddDependency(dependencies, typeId, parameter.Type, DependencyKind.ParameterType);
                }
            }
        }

        return dependencies.ToList();
    }

    private void AddDependency(ConcurrentBag<DependencyRelation> dependencies, string sourceTypeId, ITypeSymbol targetType, DependencyKind kind)
    {
        if (targetType.SpecialType != SpecialType.None) return;
        if (targetType.TypeKind == Microsoft.CodeAnalysis.TypeKind.TypeParameter) return;

        var targetTypeId = GetTypeId(targetType);
        if (targetTypeId == sourceTypeId) return;

        dependencies.Add(new DependencyRelation
        {
            SourceTypeId = sourceTypeId,
            TargetTypeId = targetTypeId,
            Kind = kind,
            Weight = 1
        });
    }

    public bool IsTypeDeclaration(SyntaxNode node)
    {
        return node is ClassDeclarationSyntax or
               InterfaceDeclarationSyntax or
               StructDeclarationSyntax or
               RecordDeclarationSyntax or
               EnumDeclarationSyntax;
    }

    private static string GetTypeId(ITypeSymbol typeSymbol)
    {
        return typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    private static Core.Enums.TypeKind MapTypeKind(INamedTypeSymbol symbol)
    {
        return symbol.TypeKind switch
        {
            Microsoft.CodeAnalysis.TypeKind.Class => symbol.IsRecord ? Core.Enums.TypeKind.Record : Core.Enums.TypeKind.Class,
            Microsoft.CodeAnalysis.TypeKind.Interface => Core.Enums.TypeKind.Interface,
            Microsoft.CodeAnalysis.TypeKind.Struct => Core.Enums.TypeKind.Struct,
            Microsoft.CodeAnalysis.TypeKind.Enum => Core.Enums.TypeKind.Enum,
            Microsoft.CodeAnalysis.TypeKind.Delegate => Core.Enums.TypeKind.Delegate,
            _ => Core.Enums.TypeKind.Class
        };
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

    private static IReadOnlyList<AttributeInfo> ExtractAttributes(INamedTypeSymbol typeSymbol)
    {
        var attributes = new List<AttributeInfo>();

        foreach (var attribute in typeSymbol.GetAttributes())
        {
            if (attribute.AttributeClass == null) continue;

            var args = new Dictionary<string, object>();

            for (int i = 0; i < attribute.ConstructorArguments.Length; i++)
            {
                var arg = attribute.ConstructorArguments[i];
                args[$"arg{i}"] = arg.Value ?? "null";
            }

            foreach (var namedArg in attribute.NamedArguments)
            {
                args[namedArg.Key] = namedArg.Value.Value ?? "null";
            }

            attributes.Add(new AttributeInfo
            {
                AttributeType = attribute.AttributeClass.ToDisplayString(),
                Arguments = args
            });
        }

        return attributes;
    }

    private static int CalculateCyclomaticComplexity(SyntaxNode node)
    {
        int complexity = 1;

        var descendants = node.DescendantNodes().ToList();

        complexity += descendants.OfType<IfStatementSyntax>().Count();
        complexity += descendants.OfType<WhileStatementSyntax>().Count();
        complexity += descendants.OfType<ForStatementSyntax>().Count();
        complexity += descendants.OfType<ForEachStatementSyntax>().Count();
        complexity += descendants.OfType<CaseSwitchLabelSyntax>().Count();
        complexity += descendants.OfType<CatchClauseSyntax>().Count();
        complexity += descendants.OfType<ConditionalExpressionSyntax>().Count();
        complexity += descendants.OfType<BinaryExpressionSyntax>()
            .Count(b => b.IsKind(SyntaxKind.LogicalAndExpression) ||
                       b.IsKind(SyntaxKind.LogicalOrExpression));

        return complexity;
    }
}