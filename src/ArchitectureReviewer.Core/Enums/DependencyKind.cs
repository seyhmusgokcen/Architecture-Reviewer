namespace ArchitectureReviewer.Core.Enums;

public enum DependencyKind
{
    FieldReference,
    PropertyReference,
    MethodCall,
    ParameterType,
    ReturnType,
    LocalVariable,
    GenericTypeArgument,
    Attribute
}