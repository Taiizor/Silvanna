using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Silvanna;
using Silvanna.Attributes;
using Silvanna.Core.Configuration;
using Silvanna.Reporting;
using Silvanna.Diagnostics;
using Silvanna.Cloud;

namespace BasicBenchmarks
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Starting Silvanna Basic Benchmarks...");
            
            // Run with default configuration
            var summary = BenchmarkRunner.Run<StringConcatenationBenchmarks>();
            
            // Test baseline management and regression detection
            Console.WriteLine("\n=== Testing Baseline Management ===");
            
            // First run: Save as baseline
            var baselineConfig = BenchmarkConfig.CreateBuilder()
                .WithWarmupCount(3)
                .WithIterationCount(10)
                .WithMemoryStats(true)
                .WithRunStrategy(RunStrategy.Throughput)
                .Build();
            
            baselineConfig.SaveAsBaseline = true;
            baselineConfig.BaselineName = "v1.0-baseline";
            
            var baselineRunner = new BenchmarkRunner(baselineConfig)
                .AddReporter(new JsonReporter())
                .AddReporter(new CsvReporter());
            
            Console.WriteLine("\n📸 Creating baseline 'v1.0-baseline'...");
            var baselineResults = baselineRunner.RunBenchmarks<StringConcatenationBenchmarks>();
            
            // Second run: Compare with baseline
            var compareConfig = BenchmarkConfig.CreateBuilder()
                .WithWarmupCount(3)
                .WithIterationCount(10)
                .WithMemoryStats(true)
                .WithRunStrategy(RunStrategy.Throughput)
                .Build();
            
            compareConfig.BaselineName = "v1.0-baseline";
            compareConfig.DetectRegressions = true;
            
            var compareRunner = new BenchmarkRunner(compareConfig)
                .AddReporter(new MarkdownReporter());
            
            Console.WriteLine("\n📊 Running benchmarks and comparing with baseline...");
            var compareResults = compareRunner.RunBenchmarks<StringConcatenationBenchmarks>();
            
            // Run with custom configuration and new features
            var config = BenchmarkConfig.CreateBuilder()
                .WithWarmupCount(3)
                .WithIterationCount(10)
                .WithMemoryStats(true)
                .WithRunStrategy(RunStrategy.Throughput)
                .Build();

            // Test new reporters and diagnosers
            var runner = new BenchmarkRunner(config)
                .AddReporter(new JsonReporter())
                .AddReporter(new CsvReporter(includeRawMeasurements: true))
                .AddReporter(new HtmlReporter())
                .AddReporter(new MarkdownReporter())
                .AddDiagnoser(new ThreadingDiagnoser())
                .AddDiagnoser(new JitDiagnoser());

            Console.WriteLine("\nRunning benchmarks with all reporters and diagnosers...");
            runner.RunBenchmarks<CollectionBenchmarks>();
            runner.RunBenchmarks<LinqBenchmarks>();
            
            // Test Hardware Counter Support
            Console.WriteLine("\n=== Testing Hardware Counter Support ===");
            
            var hwConfig = BenchmarkConfig.CreateBuilder()
                .WithWarmupCount(2)
                .WithIterationCount(5)
                .Build();
            
            var hwRunner = new BenchmarkRunner(hwConfig)
                .AddDiagnoser(new HardwareCounterDiagnoser())
                .AddReporter(new JsonReporter("hardware_counters.json"));
            
            Console.WriteLine("\n📊 Running with hardware counter diagnostics...");
            hwRunner.RunBenchmarks<CollectionBenchmarks>();
            
            // Test Cloud Dashboard Integration (optional)
            Console.WriteLine("\n=== Testing Cloud Dashboard Integration ===");
            
            var cloudConfig = new CloudDashboardConfig
            {
                ApiEndpoint = "https://silvanna-dashboard.azurewebsites.net",
                ProjectId = "silvanna-demo",
                BranchName = "main",
                AutoUpload = true,
                RealTimeMonitoring = false
            };
            
            var cloudBenchConfig = BenchmarkConfig.CreateBuilder()
                .WithWarmupCount(3)
                .WithIterationCount(5)
                .Build();
            
            cloudBenchConfig.CloudConfig = cloudConfig;
            
            var cloudRunner = new BenchmarkRunner(cloudBenchConfig);
            
            Console.WriteLine("\n☁️ Running benchmarks with cloud dashboard upload...");
            Console.WriteLine("  (Note: Upload will only work with valid API key)");
            cloudRunner.RunBenchmarks<StringConcatenationBenchmarks>();
            
            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }
    }

    [SimpleBenchmark("String Concatenation Benchmarks")]
    public class StringConcatenationBenchmarks
    {
        private string str1 = null!;
        private string str2 = null!;
        private string[] strings = null!;

        [GlobalSetup]
        public void Setup()
        {
            str1 = new string('a', 100);
            str2 = new string('b', 100);
            strings = Enumerable.Range(0, 10).Select(i => $"String{i}").ToArray();
        }

        [Benchmark(Baseline = true)]
        public string StringPlusOperator()
        {
            return str1 + str2;
        }

        [Benchmark]
        public string StringConcat()
        {
            return string.Concat(str1, str2);
        }

        [Benchmark]
        public string StringBuilder()
        {
            var sb = new StringBuilder();
            sb.Append(str1);
            sb.Append(str2);
            return sb.ToString();
        }

        [Benchmark]
        public string StringFormat()
        {
            return string.Format("{0}{1}", str1, str2);
        }

        [Benchmark]
        public string StringInterpolation()
        {
            return $"{str1}{str2}";
        }

        [Benchmark]
        public string StringJoin()
        {
            return string.Join("", strings);
        }
    }

    [SimpleBenchmark("Collection Performance")]
    public class CollectionBenchmarks
    {
        [Params(100, 1000, 10000)]
        public int Size { get; set; }

        private List<int> list = null!;
        private HashSet<int> hashSet = null!;
        private Dictionary<int, int> dictionary = null!;
        private int[] array = null!;

        [GlobalSetup]
        public void Setup()
        {
            var data = Enumerable.Range(0, Size).ToArray();
            list = new List<int>(data);
            hashSet = new HashSet<int>(data);
            dictionary = data.ToDictionary(x => x, x => x);
            array = data;
        }

        [Benchmark(Baseline = true)]
        public bool ListContains()
        {
            return list.Contains(Size / 2);
        }

        [Benchmark]
        public bool HashSetContains()
        {
            return hashSet.Contains(Size / 2);
        }

        [Benchmark]
        public bool DictionaryContainsKey()
        {
            return dictionary.ContainsKey(Size / 2);
        }

        [Benchmark]
        public bool ArrayContains()
        {
            return array.Contains(Size / 2);
        }

        [Benchmark]
        public int ListSum()
        {
            int sum = 0;
            for (int i = 0; i < list.Count; i++)
            {
                sum += list[i];
            }
            return sum;
        }

        [Benchmark]
        public int ArraySum()
        {
            int sum = 0;
            for (int i = 0; i < array.Length; i++)
            {
                sum += array[i];
            }
            return sum;
        }
    }

    [SimpleBenchmark("LINQ Performance")]
    public class LinqBenchmarks
    {
        private List<Person> people = null!;
        
        [Params(100, 1000)]
        public int Count { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            var random = new Random(42);
            people = new List<Person>(Count);
            
            for (int i = 0; i < Count; i++)
            {
                people.Add(new Person
                {
                    Id = i,
                    Name = $"Person {i}",
                    Age = random.Next(18, 65),
                    City = cities[random.Next(cities.Length)]
                });
            }
        }

        private static readonly string[] cities = { "New York", "London", "Tokyo", "Paris", "Berlin" };

        [Benchmark(Baseline = true)]
        public List<string> WhereSelectLoop()
        {
            var result = new List<string>();
            foreach (var person in people)
            {
                if (person.Age > 30)
                {
                    result.Add(person.Name);
                }
            }
            return result;
        }

        [Benchmark]
        public List<string> WhereSelectLinq()
        {
            return people
                .Where(p => p.Age > 30)
                .Select(p => p.Name)
                .ToList();
        }

        [Benchmark]
        public Dictionary<string, int> GroupByLoop()
        {
            var result = new Dictionary<string, int>();
            foreach (var person in people)
            {
                if (result.ContainsKey(person.City))
                {
                    result[person.City]++;
                }
                else
                {
                    result[person.City] = 1;
                }
            }
            return result;
        }

        [Benchmark]
        public Dictionary<string, int> GroupByLinq()
        {
            return people
                .GroupBy(p => p.City)
                .ToDictionary(g => g.Key, g => g.Count());
        }

        [Benchmark]
        public double AverageAgeLoop()
        {
            double sum = 0;
            foreach (var person in people)
            {
                sum += person.Age;
            }
            return sum / people.Count;
        }

        [Benchmark]
        public double AverageAgeLinq()
        {
            return people.Average(p => p.Age);
        }

        private class Person
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";
            public int Age { get; set; }
            public string City { get; set; } = "";
        }
    }
}
