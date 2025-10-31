using Silvanna;
using Silvanna.Attributes;
using Silvanna.Core.Configuration;
using Silvanna.Reporting;
using Silvanna.Diagnostics;
using Silvanna.Core.Analysis;
using Silvanna.Core.Engine;
using System.Text.Json;
using Silvanna.Core.Reporting;

namespace Silvanna.Benchmarks;

/// <summary>
/// Dogfooding benchmarks - using Silvanna to benchmark Silvanna!
/// </summary>
public class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("🚀 Silvanna Self-Benchmarking Suite");
        Console.WriteLine("====================================\n");

        var config = BenchmarkConfig.CreateBuilder()
            .WithWarmupCount(3)
            .WithIterationCount(10)
            .AddDiagnoser(new MemoryDiagnoser())
            .AddDiagnoser(new ThreadingDiagnoser())
            .AddReporter(new ConsoleReporter())
            .AddReporter(new HtmlReporter("silvanna-benchmark-results.html"))
            .Build();

        var runner = new BenchmarkRunner(config);

        // Run all benchmark suites
        Console.WriteLine("📊 Running Statistical Analysis Benchmarks...");
        runner.RunBenchmarks<StatisticalAnalysisBenchmarks>();

        Console.WriteLine("\n📊 Running Outlier Detection Benchmarks...");
        runner.RunBenchmarks<OutlierDetectionBenchmarks>();

        Console.WriteLine("\n📊 Running Reporting Benchmarks...");
        runner.RunBenchmarks<ReportingBenchmarks>();

        Console.WriteLine("\n📊 Running Serialization Benchmarks...");
        runner.RunBenchmarks<SerializationBenchmarks>();

        Console.WriteLine("\n✅ All benchmarks completed! Check silvanna-benchmark-results.html for detailed results.");
    }
}

[SimpleBenchmark]
[MemoryDiagnoser]
public class StatisticalAnalysisBenchmarks
{
    private List<Measurement> measurements = null!;
    private Random random = new(42);

    [Params(10, 100, 1000)]
    public int MeasurementCount { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        measurements = new List<Measurement>(MeasurementCount);
        for (int i = 0; i < MeasurementCount; i++)
        {
            measurements.Add(new Measurement
            {
                Iteration = i,
                ElapsedNanoseconds = 1000 + random.Next(100),
                Operations = 1
            });
        }
    }

    [Benchmark(Baseline = true)]
    public Statistics CalculateStatistics()
    {
        return Statistics.Calculate(measurements);
    }

    [Benchmark]
    public double CalculateMeanOnly()
    {
        double sum = 0;
        foreach (var m in measurements)
        {
            sum += m.ElapsedNanoseconds;
        }
        return sum / measurements.Count;
    }

    [Benchmark]
    public double CalculateStandardDeviation()
    {
        var stats = Statistics.Calculate(measurements);
        return stats.StdDev;
    }
}

[SimpleBenchmark]
public class OutlierDetectionBenchmarks
{
    private OutlierDetector detector = null!;
    private List<Measurement> measurements = null!;
    private Random random = new(42);

    [Params(50, 200)]
    public int DataSize { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        detector = new OutlierDetector();
        measurements = new List<Measurement>(DataSize);
        
        // Normal data
        for (int i = 0; i < DataSize - 5; i++)
        {
            measurements.Add(new Measurement
            {
                Iteration = i,
                ElapsedNanoseconds = 1000 + random.Next(-50, 50),
                Operations = 1
            });
        }
        
        // Add outliers
        for (int i = 0; i < 5; i++)
        {
            measurements.Add(new Measurement
            {
                Iteration = DataSize - 5 + i,
                ElapsedNanoseconds = 5000 + random.Next(1000),
                Operations = 1
            });
        }
    }

    [Benchmark]
    public List<Measurement> DetectWithIQR()
    {
        return detector.DetectOutliers(measurements, OutlierMethod.IQR);
    }

    [Benchmark]
    public List<Measurement> DetectWithModifiedZScore()
    {
        return detector.DetectOutliers(measurements, OutlierMethod.ModifiedZScore);
    }

    [Benchmark]
    public List<Measurement> DetectWithGrubbs()
    {
        return detector.DetectOutliers(measurements, OutlierMethod.GrubbsTest);
    }

    [Benchmark]
    public List<Measurement> DetectWithConsensus()
    {
        return detector.DetectOutliers(measurements, OutlierMethod.Consensus);
    }
}

[SimpleBenchmark]
[MemoryDiagnoser]
public class ReportingBenchmarks
{
    private BenchmarkSummary summary = null!;
    private ConsoleReporter consoleReporter = null!;
    private JsonReporter jsonReporter = null!;
    private CsvReporter csvReporter = null!;

    [GlobalSetup]
    public void Setup()
    {
        summary = CreateSampleSummary();
        consoleReporter = new ConsoleReporter();
        jsonReporter = new JsonReporter("test.json");
        csvReporter = new CsvReporter("test.csv");
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        // Clean up test files
        if (File.Exists("test.json")) File.Delete("test.json");
        if (File.Exists("test.csv")) File.Delete("test.csv");
        if (File.Exists("test-console.txt")) File.Delete("test-console.txt");
    }

    [Benchmark]
    public void GenerateConsoleReport()
    {
        using var writer = new StreamWriter("test-console.txt");
        var originalOut = Console.Out;
        Console.SetOut(writer);
        consoleReporter.GenerateReport(summary);
        Console.SetOut(originalOut);
    }

    [Benchmark]
    public void GenerateJsonReport()
    {
        jsonReporter.GenerateReport(summary);
    }

    [Benchmark]
    public void GenerateCsvReport()
    {
        csvReporter.GenerateReport(summary);
    }

    private BenchmarkSummary CreateSampleSummary()
    {
        var summary = new BenchmarkSummary();
        
        for (int i = 0; i < 10; i++)
        {
            var result = new BenchmarkResult
            {
                BenchmarkInfo = new BenchmarkInfo(
                    typeof(ReportingBenchmarks),
                    typeof(ReportingBenchmarks).GetMethod($"TestMethod{i}") ?? typeof(ReportingBenchmarks).GetMethods()[0],
                    new BenchmarkAttribute()
                )
            };

            for (int j = 0; j < 100; j++)
            {
                result.Measurements.Add(new Measurement
                {
                    Iteration = j,
                    ElapsedNanoseconds = 1000 + j * 10,
                    Operations = 1
                });
            }

            result.Statistics = Statistics.Calculate(result.Measurements);
            summary.Results.Add(result);
        }

        return summary;
    }

    public void TestMethod0() { }
    public void TestMethod1() { }
    public void TestMethod2() { }
    public void TestMethod3() { }
    public void TestMethod4() { }
    public void TestMethod5() { }
    public void TestMethod6() { }
    public void TestMethod7() { }
    public void TestMethod8() { }
    public void TestMethod9() { }
}

[SimpleBenchmark]
public class SerializationBenchmarks
{
    private BenchmarkResult result = null!;
    private string jsonString = null!;
    private JsonSerializerOptions options = null!;

    [GlobalSetup]
    public void Setup()
    {
        result = CreateSampleResult();
        options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
        jsonString = JsonSerializer.Serialize(result, options);
    }

    [Benchmark]
    public string SerializeResult()
    {
        return JsonSerializer.Serialize(result, options);
    }

    [Benchmark]
    public BenchmarkResult DeserializeResult()
    {
        return JsonSerializer.Deserialize<BenchmarkResult>(jsonString, options)!;
    }

    [Benchmark]
    public byte[] SerializeToBinary()
    {
        using var stream = new MemoryStream();
        JsonSerializer.Serialize(stream, result, options);
        return stream.ToArray();
    }

    private BenchmarkResult CreateSampleResult()
    {
        var result = new BenchmarkResult
        {
            BenchmarkInfo = new BenchmarkInfo(
                typeof(SerializationBenchmarks),
                typeof(SerializationBenchmarks).GetMethod(nameof(SerializeResult))!,
                new BenchmarkAttribute()
            )
        };

        for (int i = 0; i < 100; i++)
        {
            result.Measurements.Add(new Measurement
            {
                Iteration = i,
                ElapsedNanoseconds = 1000 + i * 5,
                Operations = 1,
                GarbageCollections = new Dictionary<int, int> { [0] = 1, [1] = 0, [2] = 0 }
            });
        }

        result.Statistics = Statistics.Calculate(result.Measurements);
        return result;
    }
}
