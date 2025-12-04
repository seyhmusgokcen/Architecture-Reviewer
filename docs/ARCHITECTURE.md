# System Architecture

## Overview

Architecture Reviewer follows a **clean architecture** pattern with clear separation of concerns across multiple layers. The system is designed for extensibility, testability, and production-grade performance.

## High-Level Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                        CLI Layer                            │
│  (Commands, Pipeline Simulation, Report Generation)         │
└─────────────────────────────┬───────────────────────────────┘
                              │
┌─────────────────────────────▼───────────────────────────────┐
│                   Application Services                      │
│  (Orchestration, Review Service, Suggestion Service)        │
└───────┬────────┬────────┬──────────┬────────────┬───────────┘
        │        │        │          │            │
   ┌────▼───┐ ┌──▼──┐ ┌───▼──┐ ┌─────▼────┐ ┌─────▼─────┐
   │Analysis│ │Graph│ │  ML  │ │Embeddings│ │    LLM    │
   │ Engine │ │Algos│ │Models│ │          │ │Suggestions│
   └────┬───┘ └──┬──┘ └──┬───┘ └─────┬────┘ └─────┬─────┘
        │        │       │           │            │
   ┌────▼────────▼───────▼───────────▼────────────▼───┐
   │              Core Domain Layer                   │
   │  (Models, Abstractions, Configuration)           │
   └──────────────────────────────────────────────────┘
```

## Core Components

### 1. Core Layer (`ArchitectureReviewer.Core`)

**Purpose**: Foundation layer containing domain models, abstractions, and configuration.

**Key Components**:

- **Models**: Domain entities representing analysis results
  - `CodeAnalysisResult`: Roslyn analysis output
  - `DependencyGraph`: Graph representation
  - `GraphMetrics`: Computed metrics
  - `ArchitectureSmell`: Detected issues
  - `RuleViolation`: Compliance failures

- **Abstractions**: Service interfaces
  - `IArchitectureReviewService`: Root orchestration
  - `ISolutionLoader`: Solution loading
  - `ICodeAnalysisService`: Code analysis
  - `IGraphAlgorithmService`: Graph computation
  - `IArchitectureSmellDetector`: Smell detection
  - `IRuleEngine`: Rule evaluation

- **Configuration**: Strongly-typed config models
  - `ReviewerConfiguration`: Root config
  - `AnalysisConfiguration`: Analysis settings
  - `RulesConfiguration`: Rule definitions
  - `MLConfiguration`: ML model settings
  - `EmbeddingsConfiguration`: Vector settings
  - `LLMConfiguration`: LLM settings

**Design Patterns**:
- Repository pattern for abstractions
- Strategy pattern for analyzers
- Builder pattern for configuration

### 2. Analysis Engine (`ArchitectureReviewer.Analysis`)

**Purpose**: Roslyn-based code analysis with semantic understanding.

**Architecture**:

```
SolutionLoader
    │
    ├─> MSBuild Workspace
    │
    ▼
CodeAnalysisService
    │
    ├─> TypeAnalyzer ──────> Extract types, interfaces, inheritance
    ├─> MethodAnalyzer ─────> Extract methods, complexity, parameters
    ├─> InvocationAnalyzer ─> Extract call graphs
    └─> SemanticAnalyzer ───> Detect reflection, async, I/O
```

**Key Algorithms**:

1. **Cyclomatic Complexity Calculation**:
   ```
   Complexity = 1 
     + if_statements
     + loops (for, while, foreach)
     + case_labels
     + catch_clauses
     + ternary_operators
     + logical_operators (&&, ||)
   ```

2. **Inheritance Depth Calculation**:
   - DFS traversal of inheritance chain
   - Maximum depth tracking
   - Cycle detection for safety

3. **Dependency Extraction**:
   - Field references
   - Property references
   - Method parameters and return types
   - Generic type arguments
   - Attribute dependencies

### 3. Graph Module (`ArchitectureReviewer.Graph`)

**Purpose**: Graph-based architectural analysis and metrics computation.

**Components**:

#### DependencyGraphBuilder
Converts analysis results into a weighted directed graph:

```csharp
Graph = {
  Nodes: [Type, Method, Property, Namespace],
  Edges: [Dependency, Inheritance, Invocation],
  Weights: Normalized importance scores
}
```

#### Graph Algorithms

**1. Strongly Connected Components (Tarjan's Algorithm)**

Time Complexity: O(V + E)

```
Algorithm Tarjan(Graph G):
  index = 0
  stack = []
  
  for each vertex v in G:
    if v.index is undefined:
      strongConnect(v)
  
  strongConnect(v):
    v.index = index
    v.lowlink = index
    index++
    stack.push(v)
    
    for each (v, w) in G.edges:
      if w.index is undefined:
        strongConnect(w)
        v.lowlink = min(v.lowlink, w.lowlink)
      else if w is on stack:
        v.lowlink = min(v.lowlink, w.index)
    
    if v.lowlink == v.index:
      # Start new SCC
      repeat:
        w = stack.pop()
      until w == v
```

**2. PageRank**

Computes architectural stability scores:

```
PageRank(v) = (1-d)/N + d * Σ(PageRank(u) / OutDegree(u))

where:
  d = damping factor (0.85)
  N = total nodes
  u = nodes with edges to v
```

**3. Betweenness Centrality**

Identifies critical architectural components:

```
Betweenness(v) = Σ(σ(s,t|v) / σ(s,t))

where:
  σ(s,t) = number of shortest paths from s to t
  σ(s,t|v) = number of those paths passing through v
```

**4. Coupling Metrics**

```
Instability(C) = FanOut(C) / (FanIn(C) + FanOut(C))

Distance from Main Sequence:
  D = |Abstractness + Instability - 1|
  
  Ideal: D ≈ 0 (on main sequence)
  Problematic: D > 0.5
```

### 4. ML Module (`ArchitectureReviewer.ML`)

**Purpose**: Machine learning classification for architecture analysis.

**Feature Engineering**:

50+ features extracted in categories:

1. **Code Metrics (10)**:
   - Line count
   - Cyclomatic complexity
   - Method/property counts
   - Average complexity

2. **Structural Features (12)**:
   - Is abstract/sealed/static
   - Interface count
   - Generic parameters
   - Average method length

3. **Graph Features (15)**:
   - Fan-in/Fan-out
   - PageRank score
   - Betweenness centrality
   - Cycle participation

4. **Semantic Features (8)**:
   - Uses reflection
   - Dynamic dispatch
   - Async boundaries
   - I/O operations

5. **Architecture Features (5)**:
   - Layer classification
   - Architectural role

**ML Models**:

| Model | Algorithm | Input Features | Output | Use Case |
|-------|-----------|----------------|--------|----------|
| Smell Classifier | LightGBM | 50+ features | Multi-class (SmellType) | Detect smell categories |
| Severity Predictor | SDCA | 15 features | Multi-class (SeverityLevel) | Assess risk level |
| Hotspot Detector | FastTree | 15 features | Binary (IsHotspot) | Find critical components |

**Training Pipeline**:

```
Data Preparation
    │
    ├─> Feature Extraction
    │
    ▼
Model Training
    │
    ├─> Cross-validation (80/20 split)
    ├─> Hyperparameter tuning
    │
    ▼
Evaluation
    │
    ├─> Accuracy, Precision, Recall, F1
    ├─> AUC-ROC curve
    │
    ▼
ONNX Export
```

### 5. Embeddings Module (`ArchitectureReviewer.Embeddings`)

**Purpose**: Semantic code search and similarity analysis.

**Architecture**:

```
Code Chunks ─────> Embedding Generator ─────> HNSW Index
                         │                          │
                         │                          │
                   [Hash-based]              [Fast k-NN Search]
                   384D Vectors              O(log N) query
```

**Chunking Strategy**:

1. Extract types, methods, properties
2. Split large types into 512-char chunks
3. Overlap 50 chars between chunks
4. Preserve semantic boundaries

**Embedding Generation**:

Deterministic hash-based approach:

```
Features = Content + Structural + Semantic

Vector[i] = tanh(Hash(Features, seed=i) / 1000)

Normalize: v = v / ||v||
```

**HNSW Index**:

Hierarchical Navigable Small World graph:

```
Parameters:
  M = 16 (connections per node)
  efConstruction = 200 (build quality)
  efSearch = 50 (search quality)

Layers: log(N) layers with exponentially fewer nodes
Search: Greedy traversal from top to bottom
```

### 6. LLM Module (`ArchitectureReviewer.LLM`)

**Purpose**: AI-powered refactoring suggestions.

**Pipeline**:

```
Issue Detection
    │
    ▼
Prompt Building ─────> PII Masking ─────> Token Budget
    │                       │                   │
    │                 [Regex-based]      [Truncation]
    │                                          │
    ▼                                          │
 LLM Service <─────────────────────────────────┘
    │
    ├─> Evidence-based suggestions
    ├─> Refactoring steps
    ├─> Code examples
    │
    ▼
Diff Generation
```

**Prompt Engineering**:

Template structure:
```
Context: You are an expert software architect
Issue: [Smell Type] - [Description]
Evidence: [Metrics, Code snippets]
Task: Provide actionable refactoring guidance
```

**PII Protection**:

Regex patterns for:
- Email addresses
- IP addresses
- Phone numbers
- Connection strings
- API keys
- Credit card numbers

### 7. CLI Module (`ArchitectureReviewer.CLI`)

**Purpose**: Command-line interface and CI/CD integration.

**Command Structure**:

```
review <solution>
  --output <path>           # Output directory
  --format <json|html|md>   # Report format
  --enable-ml               # Enable ML classification
  --enable-llm              # Enable LLM suggestions
  --min-severity <level>    # Filter by severity
```

**Pipeline Simulation**:

Stages:
1. **Checkout**: Simulate repository checkout
2. **Build**: Validate solution builds
3. **Architecture Scan**: Run full analysis
4. **Quality Gate**: Evaluate thresholds
5. **Publish**: Generate artifacts

## Data Flow

### Complete Review Flow

```
1. Load Solution
   └─> Parse .sln file
   └─> Load MSBuild workspace
   └─> Extract project references

2. Analyze Code
   └─> For each project:
       ├─> Extract syntax trees
       ├─> Build semantic models
       ├─> Analyze types/methods
       └─> Extract dependencies

3. Build Graph
   └─> Create nodes (types, methods)
   └─> Create edges (dependencies, invocations)
   └─> Normalize weights

4. Compute Metrics
   └─> Run graph algorithms
   └─> Calculate centrality
   └─> Detect cycles
   └─> Find communities

5. Detect Smells
   └─> Apply 60+ detectors
   └─> Calculate severity
   └─> Collect evidence

6. Evaluate Rules
   └─> Check layer rules
   └─> Validate coupling
   └─> Verify naming conventions
   └─> Compute compliance scores

7. ML Classification (optional)
   └─> Extract features
   └─> Run inference
   └─> Predict smells/severity

8. Embeddings (optional)
   └─> Chunk code
   └─> Generate vectors
   └─> Build HNSW index

9. Generate Suggestions (optional)
   └─> Build prompts
   └─> Mask PII
   └─> Generate recommendations

10. Export Results
    └─> Calculate health score
    └─> Generate reports (JSON/HTML/MD)
    └─> Create artifacts
```

## Performance Characteristics

### Time Complexity

| Operation | Complexity | Notes |
|-----------|------------|-------|
| Solution Loading | O(P) | P = projects |
| Code Analysis | O(N) | N = types |
| Graph Building | O(N + E) | E = edges |
| SCC Detection | O(N + E) | Tarjan's algorithm |
| PageRank | O(k(N + E)) | k = iterations (~100) |
| Cycle Detection | O(N + E) | DFS-based |
| Smell Detection | O(N × D) | D = detectors (~60) |
| ML Inference | O(N × F) | F = features (~50) |
| HNSW Search | O(log N) | Per query |

### Memory Usage

Typical analysis of 1000 types:

- **Code Analysis**: ~50 MB (AST, semantic models)
- **Graph**: ~10 MB (nodes, edges)
- **Metrics**: ~15 MB (centrality, coupling)
- **Embeddings**: ~150 MB (384D × 1000 vectors)
- **Total Peak**: ~250 MB

## Extensibility Points

### Adding New Smell Detectors

```csharp
public class MyCustomDetector : SmellDetectorBase
{
    protected override SmellType SmellType => SmellType.CustomSmell;
    protected override string SmellTitle => "My Custom Smell";
    protected override SeverityLevel DefaultSeverity => SeverityLevel.Medium;

    public IReadOnlyList<ArchitectureSmell> Detect(SmellDetectionContext context)
    {
        // Your detection logic here
        return smells;
    }
}
```

### Adding New Graph Algorithms

Implement in `ArchitectureReviewer.Graph.Algorithms`:

```csharp
public class MyCustomAlgorithm
{
    public IDictionary<string, double> Compute(DependencyGraph graph)
    {
        // Your algorithm here
        return results;
    }
}
```

### Adding New ML Features

Extend `ArchitectureFeatureExtractor`:

```csharp
private void ExtractCustomFeatures(
    Dictionary<string, double> features,
    TypeInfo type)
{
    features["MyFeature"] = CalculateFeature(type);
}
```

## Deployment Considerations

### Standalone Tool

```bash
# Publish self-contained executable
dotnet publish -c Release -r win-x64 --self-contained
dotnet publish -c Release -r linux-x64 --self-contained
dotnet publish -c Release -r osx-x64 --self-contained
```

### CI/CD Integration

```yaml
# Azure DevOps Pipeline
- task: DotNetCoreCLI@2
  inputs:
    command: 'run'
    projects: 'src/ArchitectureReviewer.CLI/*.csproj'
    arguments: 'review $(Build.SourcesDirectory)/solution.sln'
```

### Docker

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app
COPY . .
RUN dotnet publish -c Release -o out

FROM mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app
COPY --from=build /app/out .
ENTRYPOINT ["dotnet", "ArchitectureReviewer.CLI.dll"]
```

## Security Considerations

1. **PII Protection**: All prompts masked before external calls
2. **Input Validation**: Solution paths validated
3. **Resource Limits**: Configurable timeouts and memory limits
4. **Sandboxing**: No arbitrary code execution
5. **Audit Trail**: All operations logged

---

[← Back to README](../README.md) 
