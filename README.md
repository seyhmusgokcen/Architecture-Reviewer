# Architecture Reviewer for .NET Solutions

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)](https://dotnet.microsoft.com/)

> **Enterprise-grade AI-driven architecture analysis tool for .NET solutions** featuring Roslyn-based code analysis, graph algorithms, ML classification, embeddings similarity, and LLM-powered suggestions.

## 🎯 Overview

Architecture Reviewer is a comprehensive static analysis tool designed for senior software architects and engineering teams to automatically detect architectural smells, enforce compliance rules, and maintain architectural quality in large-scale .NET codebases.

### Key Capabilities

- 🔍 **Deep Code Analysis**: Roslyn-based syntax and semantic analysis with full symbol resolution
- 📊 **Graph Theory**: Dependency graph analysis using PageRank, centrality metrics, and cycle detection
- 🤖 **ML Classification**: Three trained ML.NET models for smell detection, severity prediction, and hotspot identification
- 🔎 **Embeddings Search**: HNSW-based similarity indexing for finding architectural cohorts
- 💡 **LLM Suggestions**: AI-powered refactoring recommendations with unified diff patches
- 🚀 **CI/CD Integration**: Pipeline-ready with quality gates and automated reviews
- 📈 **Rich Reporting**: JSON, HTML, and Markdown exports with interactive visualizations

## 🏗️ Architecture Smells Detected

The tool detects **60+ unique architecture smells** across multiple categories:

### SOLID Violations
- Single Responsibility Principle violations
- Open/Closed Principle violations
- Liskov Substitution Principle violations
- Interface Segregation violations
- Dependency Inversion violations

### Domain-Driven Design Issues
- Anemic Domain Models
- Bounded Context leakage
- Cross-aggregate references
- Domain logic in infrastructure

### Design Smells
- God Classes
- Cyclic Dependencies
- Tight Coupling
- Low Cohesion
- Hub-like Dependencies

### Anti-Patterns
- Async void methods
- Constructor over-injection
- Service Locator pattern
- Primitive obsession
- Reflection in hot paths



## 🚀 Quick Start

### Prerequisites

- .NET 8.0 SDK or later
- Visual Studio 2022 / VS Code / Rider (for development)
- MSBuild (included with .NET SDK)

### Installation

```bash
# Clone the repository
git clone https://github.com/seyhmusgokcen/Architecture-Reviewer.git
cd architecture-reviewer

# Build the solution
dotnet build ArchitectureReviewer.sln

# Run tests
dotnet test

# Build CLI tool
dotnet build src/ArchitectureReviewer.CLI/ArchitectureReviewer.CLI.csproj
```

### Basic Usage

```bash
# Run architecture review on a solution
dotnet run --project src/ArchitectureReviewer.CLI/ArchitectureReviewer.CLI.csproj \
  review /path/to/your/solution.sln

# With output formatting
dotnet run --project src/ArchitectureReviewer.CLI/ArchitectureReviewer.CLI.csproj \
  review /path/to/solution.sln --output ./results --format html

# Enable ML classification and LLM suggestions
dotnet run --project src/ArchitectureReviewer.CLI/ArchitectureReviewer.CLI.csproj \
  review /path/to/solution.sln --enable-ml --enable-llm

# Filter by severity
dotnet run --project src/ArchitectureReviewer.CLI/ArchitectureReviewer.CLI.csproj \
  review /path/to/solution.sln --min-severity high
```

### Example Output

```
┌───────────────────────────────────────┐
│        Architecture Reviewer          │
└───────────────────────────────────────┘

Analyzing: Project.sln

✓ Loaded 15 projects
✓ Analyzed 1,247 types
✓ Graph: 1,247 nodes, 3,891 edges
✓ Found 12 cycles, 8 hotspots
✓ Detected 34 smells (filtered by severity)
✓ Found 18 rule violations

╭───────────────────────────────────────╮
│          Review Summary               │
├────────────────────┬──────────────────┤
│ Metric             │      Value       │
├────────────────────┼──────────────────┤
│ Health Score       │      78.5        │
│ Grade              │        B         │
│ Types Analyzed     │      1247        │
│ Architecture Smells│   34 (3 critical)│
│ Rule Violations    │   18 (2 critical)│
│ Dependency Cycles  │       12         │
│ Hotspots           │        8         │
╰────────────────────┴──────────────────╯

Completed in 12.34s
```

## 📊 Features in Detail

### 1. Roslyn-Based Analysis

- **Multi-project solution support** with MSBuild workspace integration
- **Full semantic model** access for accurate symbol resolution
- **Syntax and semantic analysis** extracting:
  - Type information (classes, interfaces, structs, records)
  - Method signatures with complexity metrics
  - Inheritance and interface implementations
  - Dependency relationships
  - Invocation graphs
  - Generic type constraints
  - Async/await patterns
  - Reflection usage detection

### 2. Graph Algorithms

Implements production-grade graph algorithms for architectural analysis:

- **Tarjan's Algorithm**: Strongly connected component detection
- **PageRank**: Architectural stability scoring
- **Betweenness/Closeness Centrality**: Identifying critical components
- **Cycle Detection**: DFS-based with severity scoring
- **Community Detection**: Louvain-inspired module clustering
- **Coupling Metrics**: Fan-in/out, instability, distance from main sequence

### 3. Machine Learning Models

Three specialized ML.NET models trained for architecture analysis:

| Model | Algorithm | Purpose | Metrics |
|-------|-----------|---------|---------|
| Smell Classifier | LightGBM | Multi-class smell detection | Accuracy, Precision, Recall |
| Severity Predictor | SDCA | Risk level classification | F1-Score, AUC-ROC |
| Hotspot Detector | FastTree | Binary anomaly detection | Precision, Recall |

**Features extracted**: 50+ features including code metrics, graph properties, semantic patterns, and naming conventions.

### 4. Embeddings & Similarity

- **384-dimensional semantic vectors** generated from code chunks
- **HNSW indexing** for fast k-NN similarity search
- **SQLite fallback** for persistent storage
- **Drift detection** through embeddings snapshots
- **Component similarity** for finding architectural cohorts

### 5. LLM-Powered Suggestions

Mock mode implementation (ready for real LLM integration):

- **Prompt engineering** with evidence-based context
- **PII masking** for sensitive data protection
- **Token budgeting** with automatic truncation
- **Retry resilience** with exponential backoff
- **Unified diff generation** for code patches
- **Confidence scoring** based on evidence quality

### 6. CI/CD Integration

```yaml
# Example GitHub Actions workflow
- name: Run Architecture Review
  run: |
    dotnet run --project src/ArchitectureReviewer.CLI/ArchitectureReviewer.CLI.csproj \
      review solution.sln --output ./results
    
- name: Check Quality Gate
  run: |
    # Fail if critical issues exceed threshold
    if [ $(jq '.DetectedSmells | map(select(.Severity == "Critical")) | length' \
           results/architecture-review.json) -gt 0 ]; then
      exit 1
    fi
```

**Pipeline stages**:
1. Checkout
2. Build & Test
3. Architecture Scan
4. Quality Gate Evaluation
5. Publish Results

## 📁 Project Structure

```
ArchitectureReviewer/
├── src/
│   ├── ArchitectureReviewer.Core/          # Core models, abstractions, configuration
│   ├── ArchitectureReviewer.Analysis/      # Roslyn-based code analysis
│   ├── ArchitectureReviewer.Graph/         # Graph algorithms & metrics
│   ├── ArchitectureReviewer.ML/            # Machine learning models
│   ├── ArchitectureReviewer.Embeddings/    # Embeddings & similarity search
│   ├── ArchitectureReviewer.LLM/           # LLM suggestions (mock mode)
│   └── ArchitectureReviewer.CLI/           # Command-line interface
├── tests/
│   └── ArchitectureReviewer.Tests/         # Comprehensive test suite
├── docs/                                    # Documentation
└── README.md
```

## ⚙️ Configuration

Create a `config.json` file to customize behavior:

```json
{
  "Analysis": {
    "MaxConcurrentProjects": 4,
    "AnalyzeTests": false,
    "ExcludedNamespaces": ["System", "Microsoft"]
  },
  "Rules": {
    "LayerRules": [
      {
        "RuleId": "LR001",
        "LayerName": "Domain",
        "CanDependOn": [],
        "CannotDependOn": ["Application", "Infrastructure"]
      }
    ],
    "Thresholds": {
      "MaxCyclomaticComplexity": 15,
      "MaxMethodLength": 50,
      "MaxClassLength": 500
    }
  },
  "MachineLearning": {
    "EnableInference": true,
    "ModelStoragePath": "./models"
  }
}
```

## 📈 Metrics & Scoring

### Health Score Calculation

The overall health score (0-100) is calculated based on:

```
Score = 100 
  - (Critical Smells × 10)
  - (High Smells × 5)
  - (Medium Smells × 2)
  - (Critical Violations × 8)
  - (Cycles × 3)
  - (Hotspots × 2)
```

### Grade Assignment

| Score | Grade | Description |
|-------|-------|-------------|
| 90-100 | A | Excellent architecture |
| 80-89 | B | Good architecture with minor issues |
| 70-79 | C | Acceptable but needs improvement |
| 60-69 | D | Significant issues detected |
| 0-59 | F | Critical architectural problems |

## 🧪 Testing

Run the comprehensive test suite:

```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover

# Run specific test category
dotnet test --filter Category=Graph
```

**Test Coverage**:
- ✅ Core infrastructure tests (100+ tests)
- ✅ Analysis engine tests
- ✅ Graph algorithm tests
- ✅ Smell detection tests
- ✅ ML feature extraction tests
- ✅ Integration tests

## 📚 Documentation

Comprehensive documentation is available:

- [Architecture Guide](docs/ARCHITECTURE.md) - System design and components

### Development Setup

```bash
# Install dependencies
dotnet restore

# Build in development mode
dotnet build

# Run tests with watch mode
dotnet watch test

# Format code
dotnet format
```

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](.license) file for details.

## 👨‍💻 Author

**Seyhmus Gokcen**
- GitHub: [Seyhmus Gokcen](https://github.com/seyhmusgokcen)
- LinkedIn: [Seyhmus Gokcen](https://www.linkedin.com/in/seyhmus-gokcen/)
- Email: seyhmusgokcen@gmail.com

## 🙏 Acknowledgments

Built with:
- [Roslyn](https://github.com/dotnet/roslyn) - .NET Compiler Platform
- [ML.NET](https://github.com/dotnet/machinelearning) - Machine Learning framework
- [Spectre.Console](https://github.com/spectreconsole/spectre.console) - Beautiful console UI
- [System.CommandLine](https://github.com/dotnet/command-line-api) - Command-line parsing
- [FluentValidation](https://github.com/FluentValidation/FluentValidation) - Validation library


---
