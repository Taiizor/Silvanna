# Silvanna 🚀

> High-Performance .NET Benchmarking Library - Next Generation Performance Testing

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
[![Build Status](https://img.shields.io/badge/build-passing-brightgreen)](/)
[![NuGet](https://img.shields.io/nuget/v/Silvanna.svg)](https://www.nuget.org/packages/Silvanna)

## 🎯 What is Silvanna?

Silvanna is a modern, comprehensive benchmarking library for .NET applications designed to provide accurate, reliable, and detailed performance measurements. Inspired by BenchmarkDotNet, Silvanna offers an intuitive API, advanced features, and superior developer experience.

## ✨ Key Features

- **🔥 Fast & Accurate**: Nanosecond precision with statistical analysis
- **💾 Memory Diagnostics**: Track allocations, GC pressure, and memory patterns
- **📊 Rich Reporting**: HTML, Markdown, JSON, and custom report formats
- **⚡ Async Support**: First-class support for async/await patterns
- **🎛️ Flexible Configuration**: Fluent API and attribute-based setup
- **📈 Regression Detection**: Automatic performance regression identification
- **🔧 Extensible**: Plugin architecture for custom diagnosers and reporters

## 🚀 Quick Start

### Installation

```bash
dotnet add package Silvanna
```

### Your First Benchmark

```csharp
using Silvanna;

[SimpleBenchmark]
public class MyFirstBenchmark
{
    private List<int> data = Enumerable.Range(0, 1000).ToList();

    [Benchmark]
    public int Sum() => data.Sum();

    [Benchmark]
    public int SumLinq() => data.Aggregate(0, (a, b) => a + b);
}

class Program
{
    static void Main(string[] args)
    {
        BenchmarkRunner.Run<MyFirstBenchmark>();
    }
}
```

### Sample Output

```
|    Method |     Mean |   Error |  StdDev | Allocated |
|---------- |---------:|--------:|--------:|----------:|
|       Sum | 2.150 μs | 0.042 μs| 0.039 μs|      0 B |
|   SumLinq | 8.847 μs | 0.175 μs| 0.164 μs|     32 B |
```

## 📖 Documentation

- [Getting Started Guide](docs/getting-started.md)
- [Configuration Options](docs/configuration.md)
- [Best Practices](docs/best-practices.md)
- [API Reference](docs/api-reference/)
- [Project Specification](SILVANNA_PROJECT_SPECIFICATION.md)

## 🛠️ Advanced Usage

### Parametrized Benchmarks

```csharp
[SimpleBenchmark]
public class ParametrizedBenchmark
{
    [Params(100, 1000, 10000)]
    public int Size { get; set; }

    private int[] data;

    [GlobalSetup]
    public void Setup() => data = new int[Size];

    [Benchmark]
    public void ArrayFill() => Array.Fill(data, 42);
}
```

### Custom Configuration

```csharp
var config = new BenchmarkConfig()
    .WithWarmupCount(5)
    .WithIterationCount(100)
    .AddDiagnoser<MemoryDiagnoser>()
    .AddReporter<HtmlReporter>()
    .Build();

BenchmarkRunner.Run<MyBenchmarks>(config);
```

## 🏗️ Architecture

Silvanna is built with extensibility and performance in mind:

- **Core Engine**: Handles benchmark execution and isolation
- **Measurement System**: Collects timing, memory, and hardware metrics
- **Analysis Module**: Statistical analysis and regression detection
- **Reporting Layer**: Generates various output formats
- **Diagnostics**: Pluggable diagnostic tools

## 🤝 Contributing

We welcome contributions! Please see our [Contributing Guide](CONTRIBUTING.md) for details.

### Development Setup

```bash
# Clone the repository
git clone https://github.com/yourusername/silvanna.git

# Build the project
dotnet build

# Run tests
dotnet test

# Run benchmarks (dogfooding!)
dotnet run --project benchmarks/Silvanna.Benchmarks
```

## 📊 Performance Goals

- **Overhead**: < 1% measurement overhead
- **Accuracy**: ±1ns timing precision
- **Memory**: < 100MB runtime footprint
- **Startup**: < 10ms initialization time

## 🗺️ Roadmap

- ✅ Core benchmarking engine
- ✅ Basic statistical analysis
- 🔄 Memory diagnostics (in progress)
- 📅 Hardware counter support
- 📅 Cloud dashboard integration
- 📅 IDE plugins (VS/Rider)

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🙏 Acknowledgments

- Inspired by [BenchmarkDotNet](https://github.com/dotnet/BenchmarkDotNet)
- Statistical algorithms from MathNet.Numerics
- Community contributors and testers

## 📞 Support

- [GitHub Issues](https://github.com/yourusername/silvanna/issues)
- [Discussions](https://github.com/yourusername/silvanna/discussions)
- [Stack Overflow](https://stackoverflow.com/questions/tagged/silvanna)

---

**Made with ❤️ for the .NET community**
