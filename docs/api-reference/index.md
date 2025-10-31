# Silvanna API Reference

Complete API documentation for Silvanna benchmarking library.

## Namespaces

### Core
- [Silvanna](silvanna.md) - Main namespace with BenchmarkRunner
- [Silvanna.Attributes](attributes.md) - Benchmark attributes
- [Silvanna.Core.Configuration](configuration.md) - Configuration classes
- [Silvanna.Core.Engine](engine.md) - Execution engine
- [Silvanna.Core.Analysis](analysis.md) - Statistical analysis

### Reporting
- [Silvanna.Reporting](reporting.md) - Reporting interfaces and implementations

### Diagnostics
- [Silvanna.Diagnostics](diagnostics.md) - Diagnostic tools

### Cloud
- [Silvanna.Cloud](cloud.md) - Cloud integration

## Quick Reference

### Running Benchmarks

```csharp
// Simple run
BenchmarkRunner.Run<MyBenchmarks>();

// With configuration
var config = BenchmarkConfig.CreateBuilder()
    .WithWarmupCount(5)
    .WithIterationCount(100)
    .Build();

var runner = new BenchmarkRunner(config);
runner.RunBenchmarks<MyBenchmarks>();
```

### Defining Benchmarks

```csharp
[SimpleBenchmark]
public class MyBenchmarks
{
    [Benchmark]
    public void MyMethod()
    {
        // Code to benchmark
    }
}
```

### Common Attributes

| Attribute | Description |
|-----------|-------------|
| `[SimpleBenchmark]` | Marks a class as containing benchmarks |
| `[Benchmark]` | Marks a method as a benchmark |
| `[GlobalSetup]` | Runs once before all benchmarks |
| `[GlobalCleanup]` | Runs once after all benchmarks |
| `[IterationSetup]` | Runs before each iteration |
| `[IterationCleanup]` | Runs after each iteration |
| `[Params]` | Provides parameter values |
| `[ParamsSource]` | Provides parameter values from a method |

### Configuration Options

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| WarmupCount | int | 3 | Number of warmup iterations |
| IterationCount | int | 10 | Number of measurement iterations |
| IterationTime | int | 500 | Target time per iteration (ms) |
| RunStrategy | enum | Throughput | Execution strategy |
| MemoryUnit | enum | Bytes | Memory display unit |
| TimeUnit | enum | Auto | Time display unit |

## Class Hierarchy

```
BenchmarkRunner
├── BenchmarkDiscovery
├── BenchmarkExecutor
│   ├── InProcessExecutor
│   └── IsolatedExecutor
├── BenchmarkValidator
└── BenchmarkInvoker

BenchmarkResult
├── BenchmarkInfo
├── Statistics
├── Measurements
└── DiagnosticResults

BenchmarkConfig
├── RunSettings
├── DiagnoserSettings
└── ReporterSettings
```

## Interfaces

### Core Interfaces

```csharp
public interface IBenchmarkRunner
{
    BenchmarkSummary RunBenchmarks<T>();
    BenchmarkSummary RunBenchmarks(Type benchmarkType);
    Task<BenchmarkSummary> RunBenchmarksAsync<T>();
}

public interface IBenchmarkExecutor
{
    BenchmarkResult Execute(BenchmarkInfo info, BenchmarkConfig config);
}

public interface IBenchmarkValidator
{
    ValidationResult Validate(Type benchmarkType);
}
```

### Diagnostic Interfaces

```csharp
public interface IDiagnoser
{
    string Name { get; }
    void BeforeBenchmark(BenchmarkInfo info);
    void BeforeIteration(int iteration);
    void AfterIteration(int iteration, TimeSpan elapsed);
    void AfterBenchmark(BenchmarkInfo info);
    DiagnosticResult GetResults();
}
```

### Reporter Interfaces

```csharp
public interface IReporter
{
    void GenerateReport(BenchmarkSummary summary);
}

public interface IAsyncReporter
{
    Task GenerateReportAsync(BenchmarkSummary summary);
}
```

## Extension Methods

### Configuration Extensions

```csharp
public static class BenchmarkConfigExtensions
{
    public static BenchmarkConfigBuilder WithDiagnoser<T>(this BenchmarkConfigBuilder builder)
        where T : IDiagnoser, new();
    
    public static BenchmarkConfigBuilder WithReporter<T>(this BenchmarkConfigBuilder builder)
        where T : IReporter, new();
}
```

### Statistics Extensions

```csharp
public static class StatisticsExtensions
{
    public static double GetPercentile(this Statistics stats, double percentile);
    public static double GetConfidenceInterval(this Statistics stats, double confidence);
    public static bool IsStatisticallySignificant(this Statistics stats, Statistics other);
}
```

## Examples

### Custom Diagnoser

```csharp
public class CustomDiagnoser : IDiagnoser
{
    public string Name => "Custom";
    
    public void BeforeBenchmark(BenchmarkInfo info)
    {
        // Setup
    }
    
    public DiagnosticResult GetResults()
    {
        return new DiagnosticResult
        {
            DiagnoserName = Name,
            Metrics = new Dictionary<string, object>()
        };
    }
}
```

### Custom Reporter

```csharp
public class CustomReporter : IReporter
{
    public void GenerateReport(BenchmarkSummary summary)
    {
        foreach (var result in summary.Results)
        {
            Console.WriteLine($"{result.BenchmarkInfo.Name}: {result.Statistics.Mean}");
        }
    }
}
```

## See Also

- [Getting Started](../getting-started.md)
- [Configuration Guide](../configuration.md)
- [Writing Benchmarks](../writing-benchmarks.md)
- [Best Practices](../best-practices.md)
