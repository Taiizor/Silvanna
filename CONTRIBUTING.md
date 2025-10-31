# Contributing to Silvanna 🤝

First off, thank you for considering contributing to Silvanna! It's people like you that make Silvanna such a great tool.

## Table of Contents
- [Code of Conduct](#code-of-conduct)
- [Getting Started](#getting-started)
- [How Can I Contribute?](#how-can-i-contribute)
- [Development Setup](#development-setup)
- [Pull Request Process](#pull-request-process)
- [Style Guidelines](#style-guidelines)
- [Community](#community)

## Code of Conduct

This project and everyone participating in it is governed by the [Silvanna Code of Conduct](CODE_OF_CONDUCT.md). By participating, you are expected to uphold this code.

## Getting Started

1. Fork the repository on GitHub
2. Clone your fork locally
3. Create a branch for your contribution
4. Make your changes
5. Push to your fork and submit a pull request

## How Can I Contribute?

### Reporting Bugs 🐛

Before creating bug reports, please check existing issues as you might find out that you don't need to create one. When you are creating a bug report, please include as many details as possible:

- **Use a clear and descriptive title**
- **Describe the exact steps to reproduce the problem**
- **Provide specific examples to demonstrate the steps**
- **Describe the behavior you observed after following the steps**
- **Explain which behavior you expected to see instead and why**
- **Include details about your configuration and environment**

### Suggesting Enhancements 💡

Enhancement suggestions are tracked as GitHub issues. When creating an enhancement suggestion, please include:

- **Use a clear and descriptive title**
- **Provide a step-by-step description of the suggested enhancement**
- **Provide specific examples to demonstrate the steps**
- **Describe the current behavior and explain which behavior you expected**
- **Explain why this enhancement would be useful**

### Your First Code Contribution

Unsure where to begin contributing? You can start by looking through these issues:

- Issues labeled `good first issue` - issues which should only require a few lines of code
- Issues labeled `help wanted` - issues which should be a bit more involved than beginner issues

## Development Setup

### Prerequisites

- .NET 8.0 SDK or later
- Visual Studio 2022 / VS Code / Rider
- Git

### Building the Project

```bash
# Clone your fork
git clone https://github.com/Taiizor/Silvanna.git
cd Silvanna

# Restore dependencies
dotnet restore

# Build the solution
dotnet build

# Run tests
dotnet test

# Run benchmarks
dotnet run --project samples/BasicBenchmarks
```

### Project Structure

```
Silvanna/
├── src/                    # Source code
│   ├── Silvanna.Core/      # Core library
│   ├── Silvanna.Reporting/ # Reporting modules
│   ├── Silvanna.Diagnostics/ # Diagnostic tools
│   └── Silvanna.Cloud/     # Cloud integration
├── tests/                  # Unit tests
├── samples/                # Sample projects
├── benchmarks/             # Performance tests
└── docs/                   # Documentation
```

## Pull Request Process

1. **Update the README.md** with details of changes to the interface, if applicable
2. **Update the CHANGELOG.md** with a note describing your changes
3. **Add tests** for any new functionality
4. **Ensure all tests pass** by running `dotnet test`
5. **Follow the style guidelines** below
6. **Update documentation** if you're changing functionality
7. **Request review** from maintainers

### PR Title Format

Use conventional commits format:
- `feat:` New feature
- `fix:` Bug fix
- `docs:` Documentation changes
- `style:` Code style changes
- `refactor:` Code refactoring
- `test:` Test additions or changes
- `chore:` Maintenance tasks

Example: `feat: Add memory profiling support`

## Style Guidelines

### C# Coding Standards

We follow the [.NET coding conventions](https://docs.microsoft.com/en-us/dotnet/csharp/programming-guide/inside-a-program/coding-conventions):

- Use PascalCase for type names and public members
- Use camelCase for private fields and local variables
- Prefix private fields with underscore `_`
- Use `var` when the type is obvious
- Prefer expression-bodied members for simple operations
- Use meaningful and descriptive names

### Example Code Style

```csharp
public class BenchmarkRunner
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<BenchmarkRunner> _logger;

    public BenchmarkRunner(IConfiguration configuration, ILogger<BenchmarkRunner> logger)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<BenchmarkResult> RunAsync(Type benchmarkType)
    {
        _logger.LogInformation("Starting benchmark for {Type}", benchmarkType.Name);
        
        var result = await ExecuteBenchmarkAsync(benchmarkType);
        
        return result;
    }
}
```

### Documentation

- All public APIs must have XML documentation
- Include examples in documentation where helpful
- Keep comments concise and relevant
- Update documentation when changing functionality

### Testing

- Write unit tests for all new functionality
- Maintain or improve code coverage (minimum 80%)
- Use descriptive test names following the pattern: `MethodName_StateUnderTest_ExpectedBehavior`
- Use FluentAssertions for test assertions

## Commit Guidelines

- Keep commits small and focused
- Write clear, meaningful commit messages
- Reference issues and pull requests liberally
- Never commit directly to main branch

### Commit Message Format

```
<type>(<scope>): <subject>

<body>

<footer>
```

Example:
```
feat(benchmark): Add support for async benchmarks

- Implemented async benchmark execution
- Added TaskAwaiter for proper async handling
- Updated result aggregation for async operations

Fixes #123
```

## Recognition

Contributors who have made significant contributions will be recognized in:
- The README.md Contributors section
- The project's CONTRIBUTORS file
- Release notes

## Questions?

Feel free to:
- Open an issue with your question
- Start a discussion in GitHub Discussions
- Contact the maintainers

Thank you for contributing to Silvanna! 🚀
