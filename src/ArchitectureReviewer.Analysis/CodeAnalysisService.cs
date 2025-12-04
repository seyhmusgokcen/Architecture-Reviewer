using ArchitectureReviewer.Analysis.Interfaces;
using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace ArchitectureReviewer.Analysis;

/// <summary>
/// Analyzes code using Roslyn to extract architectural elements
/// </summary>
public sealed class CodeAnalysisService : ICodeAnalysisService
{
    private readonly ILogger<CodeAnalysisService> _logger;
    private readonly AnalysisConfiguration _config;
    private readonly ITypeAnalyzer _typeAnalyzer;
    private readonly IMethodAnalyzer _methodAnalyzer;
    private readonly IInvocationAnalyzer _invocationAnalyzer;
    private readonly ISemanticAnalyzer _semanticAnalyzer;

    public CodeAnalysisService(
        ILogger<CodeAnalysisService> logger,
        AnalysisConfiguration config,
        ITypeAnalyzer typeAnalyzer,
        IMethodAnalyzer methodAnalyzer,
        IInvocationAnalyzer invocationAnalyzer,
        ISemanticAnalyzer semanticAnalyzer)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _typeAnalyzer = typeAnalyzer ?? throw new ArgumentNullException(nameof(typeAnalyzer));
        _methodAnalyzer = methodAnalyzer ?? throw new ArgumentNullException(nameof(methodAnalyzer));
        _invocationAnalyzer = invocationAnalyzer ?? throw new ArgumentNullException(nameof(invocationAnalyzer));
        _semanticAnalyzer = semanticAnalyzer ?? throw new ArgumentNullException(nameof(semanticAnalyzer));
    }

    public async Task<CodeAnalysisResult> AnalyzeWorkspaceAsync(
        SolutionWorkspace workspace,
        CancellationToken cancellationToken = default)
    {
        if (workspace == null)
        {
            throw new ArgumentNullException(nameof(workspace));
        }

        _logger.LogInformation("Starting code analysis for solution: {Name}", workspace.SolutionName);

        var msBuildWorkspace = workspace.RoslynWorkspace as MSBuildWorkspace
            ?? throw new InvalidOperationException("Invalid workspace type");

        var solution = msBuildWorkspace.CurrentSolution;

        var types = new ConcurrentBag<Core.Models.TypeInfo>();
        var methods = new ConcurrentBag<Core.Models.MethodInfo>();
        var properties = new ConcurrentBag<Core.Models.PropertyInfo>();
        var invocations = new ConcurrentBag<InvocationInfo>();
        var inheritanceRelations = new ConcurrentBag<InheritanceRelation>();
        var dependencies = new ConcurrentBag<DependencyRelation>();
        var semanticContexts = new ConcurrentDictionary<string, SemanticContext>();

        var projectTasks = solution.Projects
            .Where(p => ShouldAnalyzeProject(p))
            .Select(async project =>
            {
                try
                {
                    await AnalyzeProjectAsync(
                        project,
                        types,
                        methods,
                        properties,
                        invocations,
                        inheritanceRelations,
                        dependencies,
                        semanticContexts,
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to analyze project: {Name}", project.Name);
                }
            });

        await Task.WhenAll(projectTasks);

        _logger.LogInformation(
            "Analysis complete: {TypeCount} types, {MethodCount} methods, {InvocationCount} invocations",
            types.Count, methods.Count, invocations.Count);

        return new CodeAnalysisResult
        {
            Types = types.ToList(),
            Methods = methods.ToList(),
            Properties = properties.ToList(),
            Invocations = invocations.ToList(),
            InheritanceRelations = inheritanceRelations.ToList(),
            Dependencies = dependencies.ToList(),
            SemanticContexts = semanticContexts.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
        };
    }

    private async Task AnalyzeProjectAsync(
        Project project,
        ConcurrentBag<Core.Models.TypeInfo> types,
        ConcurrentBag<Core.Models.MethodInfo> methods,
        ConcurrentBag<Core.Models.PropertyInfo> properties,
        ConcurrentBag<InvocationInfo> invocations,
        ConcurrentBag<InheritanceRelation> inheritanceRelations,
        ConcurrentBag<DependencyRelation> dependencies,
        ConcurrentDictionary<string, SemanticContext> semanticContexts,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Analyzing project: {Name}", project.Name);

        var compilation = await project.GetCompilationAsync(cancellationToken);
        if (compilation == null) return;

        var documentTasks = project.Documents
            .Where(d => ShouldAnalyzeDocument(d))
            .Select(async document =>
            {
                await AnalyzeDocumentAsync(
                    document,
                    compilation,
                    project.Id.Id.ToString(),
                    types,
                    methods,
                    properties,
                    invocations,
                    inheritanceRelations,
                    dependencies,
                    semanticContexts,
                    cancellationToken);
            });

        await Task.WhenAll(documentTasks);
    }

    private async Task AnalyzeDocumentAsync(
        Document document,
        Compilation compilation,
        string projectId,
        ConcurrentBag<Core.Models.TypeInfo> types,
        ConcurrentBag<MethodInfo> methods,
        ConcurrentBag<PropertyInfo> properties,
        ConcurrentBag<InvocationInfo> invocations,
        ConcurrentBag<InheritanceRelation> inheritanceRelations,
        ConcurrentBag<DependencyRelation> dependencies,
        ConcurrentDictionary<string, SemanticContext> semanticContexts,
        CancellationToken cancellationToken)
    {
        var syntaxTree = await document.GetSyntaxTreeAsync(cancellationToken);
        if (syntaxTree == null) return;

        var semanticModel = compilation.GetSemanticModel(syntaxTree);
        var root = await syntaxTree.GetRootAsync(cancellationToken);

        var extractedTypes = _typeAnalyzer.ExtractTypes(root, semanticModel, projectId, cancellationToken);
        foreach (var type in extractedTypes)
        {
            types.Add(type);

            // Fix: Add null check before calling GetDeclaredSymbol
            var typeDeclaration = root.DescendantNodes()
                .FirstOrDefault(n => _typeAnalyzer.IsTypeDeclaration(n));

            if (typeDeclaration != null)
            {
                var typeSymbol = semanticModel.GetDeclaredSymbol(typeDeclaration);
                if (typeSymbol is INamedTypeSymbol namedType)
                {
                    var typeInheritance = _typeAnalyzer.ExtractInheritance(namedType, type.TypeId);
                    foreach (var relation in typeInheritance)
                    {
                        inheritanceRelations.Add(relation);
                    }

                    var typeDependencies = _typeAnalyzer.ExtractDependencies(namedType, type.TypeId);
                    foreach (var dep in typeDependencies)
                    {
                        dependencies.Add(dep);
                    }
                }
            }
        }

        var extractedMethods = _methodAnalyzer.ExtractMethods(root, semanticModel, cancellationToken);
        foreach (var method in extractedMethods)
        {
            methods.Add(method);
        }

        var extractedProperties = _methodAnalyzer.ExtractProperties(root, semanticModel, cancellationToken);
        foreach (var property in extractedProperties)
        {
            properties.Add(property);
        }

        var extractedInvocations = _invocationAnalyzer.ExtractInvocations(root, semanticModel, cancellationToken);
        foreach (var invocation in extractedInvocations)
        {
            invocations.Add(invocation);
        }

        var contexts = _semanticAnalyzer.ExtractSemanticContexts(root, semanticModel, cancellationToken);
        foreach (var context in contexts)
        {
            semanticContexts.TryAdd(context.SymbolId, context);
        }
    }

    private bool ShouldAnalyzeProject(Project project)
    {
        if (_config.ExcludedProjects.Any(p =>
            project.Name.Contains(p, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (!_config.AnalyzeTests && IsTestProject(project))
        {
            return false;
        }

        return true;
    }

    private bool ShouldAnalyzeDocument(Document document)
    {
        if (document.FilePath == null) return false;

        if (!_config.AnalyzeGeneratedCode &&
            (document.FilePath.Contains(".g.cs") ||
             document.FilePath.Contains(".designer.cs")))
        {
            return false;
        }

        return true;
    }

    private static bool IsTestProject(Project project)
    {
        return project.Name.Contains("Test", StringComparison.OrdinalIgnoreCase) ||
               project.Name.Contains("Spec", StringComparison.OrdinalIgnoreCase);
    }
}