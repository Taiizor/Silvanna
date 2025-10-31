# Getting Started with Silvanna

Welcome to Silvanna! This guide will help you get up and running with performance benchmarking in minutes.

## Table of Contents
- [Installation](#installation)
- [Your First Benchmark](#your-first-benchmark)
- [Understanding Results](#understanding-results)
- [Basic Configuration](#basic-configuration)
- [Next Steps](#next-steps)

## Installation

### Via Package Manager Console
```powershell
Install-Package Silvanna
```

### Via .NET CLI
```bash
dotnet add package Silvanna
```

### Via PackageReference
```xml
<PackageReference Include="Silvanna" Version="1.0.0" />
```

## Your First Benchmark

### Step 1: Create a Benchmark Class

Create a new class and mark it with the `[SimpleBenchmark]` attribute:

```csharp
using Silvanna;
using Silvanna.Attributes;

[SimpleBenchmark]
public class StringBenchmarks
{
    private string text = "Hello, World!";
    
    [Benchmark]
    public string StringConcat()
    {
        return "Hello" + ", " + "World" + "!";
    }
    
    [Benchmark]
    public string StringInterpolation()
    {
        return $"Hello, World!";
    }
    
    [Benchmark(Baseline = true)]
    public string StringFormat()
    {
        return string.Format("Hello, {0}!", "World");
    }
}
```

### Step 2: Run the Benchmark

```csharp
using Silvanna;

class Program
{
    static void Main(string[] args)
    {
        var summary = BenchmarkRunner.Run<StringBenchmarks>();
        
        // Results are automatically displayed in the console
        // You can also access the summary for further processing
        Console.WriteLine($"Total benchmarks run: {summary.Results.Count}");
    }
}
```

### Step 3: View the Results

When you run the benchmark, you'll see output like this:

```
========================================
Silvanna Benchmark Results
========================================
Environment:
  OS: Windows 11
  .NET: 8.0.0
  CPU: Intel Core i7-9700K @ 3.60GHz
  Memory: 16 GB

StringBenchmarks
|            Method |     Mean |   Error |  StdDev | Ratio | Allocated |
|------------------ |---------:|--------:|--------:|------:|----------:|
|      StringConcat | 45.23 ns | 0.91 ns | 1.23 ns |  2.31 |      88 B |
| StringInterpolation | 19.87 ns | 0.39 ns | 0.52 ns |  1.01 |      40 B |
|    StringFormat * | 19.58 ns | 0.41 ns | 0.55 ns |  1.00 |      40 B |

* Baseline
```

## Understanding Results

### Key Metrics

- **Mean**: Average execution time
- **Error**: Half of 99.9% confidence interval
- **StdDev**: Standard deviation of measurements
- **Ratio**: Performance relative to baseline (1.00 = baseline)
- **Allocated**: Memory allocated per operation

### Statistical Significance

Silvanna automatically performs statistical analysis to ensure reliable results:
- Multiple iterations for accuracy
- Outlier detection and removal
- Confidence intervals calculation

## Basic Configuration

### Using Fluent API

```csharp
var config = BenchmarkConfig.CreateBuilder()
    .WithWarmupCount(3)          // Number of warmup iterations
    .WithIterationCount(10)       // Number of measurement iterations
    .WithIterationTime(500)       // Target time per iteration (ms)
    .AddDiagnoser<MemoryDiagnoser>()
    .AddReporter<HtmlReporter>()
    .Build();

var runner = new BenchmarkRunner(config);
runner.RunBenchmarks<StringBenchmarks>();
```

### Using Attributes

```csharp
[SimpleBenchmark]
[WarmupCount(5)]
[IterationCount(20)]
[MemoryDiagnoser]
public class MyBenchmarks
{
    // Your benchmarks here
}
```

### Common Configuration Options

| Option | Description | Default |
|--------|-------------|---------|
| WarmupCount | Number of warmup iterations | 3 |
| IterationCount | Number of measurement iterations | 10 |
| IterationTime | Target time per iteration (ms) | 500 |
| RunStrategy | Throughput, ColdStart, or Monitoring | Throughput |
| MemoryDiagnoser | Track memory allocations | Disabled |

## Parameterized Benchmarks

Test your code with different input sizes:

```csharp
[SimpleBenchmark]
public class CollectionBenchmarks
{
    [Params(10, 100, 1000)]
    public int Size { get; set; }
    
    private List<int> list;
    private int[] array;
    
    [GlobalSetup]
    public void Setup()
    {
        list = Enumerable.Range(0, Size).ToList();
        array = Enumerable.Range(0, Size).ToArray();
    }
    
    [Benchmark]
    public int ListSum() => list.Sum();
    
    [Benchmark]
    public int ArraySum() => array.Sum();
}
```

## Async Benchmarks

Silvanna fully supports async operations:

```csharp
[SimpleBenchmark]
public class AsyncBenchmarks
{
    private HttpClient httpClient = new HttpClient();
    
    [Benchmark]
    public async Task<string> HttpGetAsync()
    {
        var response = await httpClient.GetAsync("https://api.github.com");
        return await response.Content.ReadAsStringAsync();
    }
    
    [Benchmark]
    public async Task DelayAsync()
    {
        await Task.Delay(100);
    }
}
```

## Best Practices

1. **Use Baselines**: Mark one method as baseline for comparison
2. **Adequate Iterations**: Ensure enough iterations for statistical significance
3. **Warmup**: Always include warmup to account for JIT compilation
4. **Isolation**: Run benchmarks in Release mode without debugger attached
5. **Parameters**: Test with realistic data sizes
6. **Memory**: Track allocations to identify memory pressure

## Next Steps

- [Configuration Guide](configuration.md) - Advanced configuration options
- [Writing Benchmarks](writing-benchmarks.md) - Best practices and patterns
- [Custom Diagnosers](custom-diagnosers.md) - Extend Silvanna's capabilities
- [Cloud Integration](cloud-integration.md) - Upload results to dashboard
- [API Reference](api-reference/index.md) - Complete API documentation

## Troubleshooting

### Common Issues

**Issue**: Results vary significantly between runs
**Solution**: Increase iteration count, ensure no other processes are running

**Issue**: Benchmark runs very slowly
**Solution**: Reduce iteration time target or parameter sizes

**Issue**: OutOfMemoryException
**Solution**: Use smaller data sets or enable memory diagnostics to identify leaks

## Getting Help

- [GitHub Issues](https://github.com/Taiizor/Silvanna/issues) - Report bugs or request features
- [Discussions](https://github.com/Taiizor/Silvanna/discussions) - Ask questions
- [Stack Overflow](https://stackoverflow.com/questions/tagged/silvanna) - Community support

---

Happy Benchmarking! 🚀
