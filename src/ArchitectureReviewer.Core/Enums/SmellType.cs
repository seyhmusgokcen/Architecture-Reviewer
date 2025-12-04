namespace ArchitectureReviewer.Core.Enums;

/// <summary>
/// Types of architecture smells
/// </summary>
public enum SmellType
{
    // Layer violations
    LayerSkipping,
    LayerInversion,
    CrossCuttingConcern,

    // Coupling issues
    TightCoupling,
    CyclicDependency,
    HubLikeDependency,
    UnstableInterface,

    // Cohesion issues
    LowCohesion,
    FeatureEnvy,
    InappropriateIntimacy,

    // SOLID violations
    SingleResponsibilityViolation,
    OpenClosedViolation,
    LiskovSubstitutionViolation,
    InterfaceSegregationViolation,
    DependencyInversionViolation,

    // DDD violations
    AnemicDomainModel,
    BoundedContextLeakage,
    CrossAggregateReference,
    DomainLogicInInfrastructure,

    // Design issues
    GodClass,
    DataClass,
    PrimitiveObsession,
    ShotgunSurgery,
    DivergentChange,
    ParallelInheritanceHierarchy,

    // Async issues
    AsyncVoidMethod,
    MissingConfigureAwait,
    AsyncOverSyncBlocking,
    FireAndForget,

    // DI issues
    ServiceLocatorAntiPattern,
    ConstructorOverInjection,
    AmbientContext,

    // Security issues
    HardcodedSecrets,
    InsecureCommunication,
    MissingInputValidation,
    ExcessivePermissions,

    // Reflection issues
    ReflectionHotPath,
    DynamicDispatchOveruse,

    // Naming issues
    InconsistentNaming,
    MisleadingName,
    AbbreviationOveruse
}