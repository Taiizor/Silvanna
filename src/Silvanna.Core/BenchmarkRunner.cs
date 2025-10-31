using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Silvanna.Attributes;
using Silvanna.Core.Engine;
using Silvanna.Core.Configuration;
using Silvanna.Core.Reporting;
using Silvanna.Core.Analysis;
using Silvanna.Core.Diagnostics;
using Silvanna.Core.Baseline;
using Silvanna.Core.Engine.ProcessIsolation;

namespace Silvanna
{
    /// <summary>
    /// The main entry point for running benchmarks.
    /// </summary>
    public class BenchmarkRunner
    {
        private readonly BenchmarkConfig _config;
        private readonly List<IReporter> _reporters;
        private readonly List<IDiagnoser> _diagnosers;
        private readonly BaselineManager _baselineManager;
        private readonly RegressionDetector _regressionDetector;
        private IsolatedBenchmarkExecutor? _isolatedExecutor;

        /// <summary>
        /// Initializes a new instance of the <see cref="BenchmarkRunner"/> class with default configuration.
        /// </summary>
        public BenchmarkRunner() : this(BenchmarkConfig.Default)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="BenchmarkRunner"/> class with specified configuration.
        /// </summary>
        public BenchmarkRunner(BenchmarkConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _reporters = new List<IReporter> { new ConsoleReporter() };
            _diagnosers = new List<IDiagnoser>();
            _baselineManager = new BaselineManager();
            _regressionDetector = new RegressionDetector();
            
            if (_config.ProcessIsolation)
            {
                _isolatedExecutor = new IsolatedBenchmarkExecutor(_config);
            }
        }

        /// <summary>
        /// Adds a diagnoser to the benchmark runner.
        /// </summary>
        public BenchmarkRunner AddDiagnoser(IDiagnoser diagnoser)
        {
            _diagnosers.Add(diagnoser);
            return this;
        }

        /// <summary>
        /// Adds a reporter to the benchmark runner.
        /// </summary>
        public BenchmarkRunner AddReporter(IReporter reporter)
        {
            _reporters.Add(reporter);
            return this;
        }

        /// <summary>
        /// Runs all benchmarks in the specified type.
        /// </summary>
        /// <typeparam name="T">The type containing benchmarks.</typeparam>
        /// <returns>A summary of benchmark results.</returns>
        public static BenchmarkSummary Run<T>() where T : class
        {
            return new BenchmarkRunner().RunBenchmarks<T>();
        }

        /// <summary>
        /// Runs all benchmarks in the specified type with configuration.
        /// </summary>
        /// <typeparam name="T">The type containing benchmarks.</typeparam>
        /// <param name="config">The benchmark configuration.</param>
        /// <returns>A summary of benchmark results.</returns>
        public static BenchmarkSummary Run<T>(BenchmarkConfig config) where T : class
        {
            return new BenchmarkRunner(config).RunBenchmarks<T>();
        }

        /// <summary>
        /// Runs all benchmarks in the specified assembly.
        /// </summary>
        /// <param name="assembly">The assembly containing benchmarks.</param>
        /// <returns>A summary of benchmark results.</returns>
        public static BenchmarkSummary Run(Assembly assembly)
        {
            return new BenchmarkRunner().RunBenchmarks(assembly);
        }

        /// <summary>
        /// Runs benchmarks in the specified type.
        /// </summary>
        /// <typeparam name="T">The type containing benchmarks.</typeparam>
        /// <returns>A summary of benchmark results.</returns>
        public BenchmarkSummary RunBenchmarks<T>() where T : class
        {
            return RunBenchmarks(typeof(T));
        }

        /// <summary>
        /// Runs benchmarks in the specified type.
        /// </summary>
        /// <param name="type">The type containing benchmarks.</param>
        /// <returns>A summary of benchmark results.</returns>
        public BenchmarkSummary RunBenchmarks(Type type)
        {
            var benchmarks = DiscoverBenchmarks(type);
            return ExecuteBenchmarks(benchmarks);
        }

        /// <summary>
        /// Runs all benchmarks in the specified assembly.
        /// </summary>
        /// <param name="assembly">The assembly containing benchmarks.</param>
        /// <returns>A summary of benchmark results.</returns>
        public BenchmarkSummary RunBenchmarks(Assembly assembly)
        {
            var types = assembly.GetTypes()
                .Where(t => t.GetCustomAttribute<SimpleBenchmarkAttribute>() != null);

            var allBenchmarks = new List<BenchmarkInfo>();
            foreach (var type in types)
            {
                allBenchmarks.AddRange(DiscoverBenchmarks(type));
            }

            return ExecuteBenchmarks(allBenchmarks);
        }

        private List<BenchmarkInfo> DiscoverBenchmarks(Type type)
        {
            var benchmarks = new List<BenchmarkInfo>();

            // Check if type has SimpleBenchmark attribute
            var classAttribute = type.GetCustomAttribute<SimpleBenchmarkAttribute>();
            if (classAttribute?.Skip == true)
                return benchmarks;

            // Find all benchmark methods
            var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.GetCustomAttribute<BenchmarkAttribute>() != null);

            // Find setup and cleanup methods
            var setupMethod = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.GetCustomAttribute<GlobalSetupAttribute>() != null);

            var cleanupMethod = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.GetCustomAttribute<GlobalCleanupAttribute>() != null);

            // Find parameters
            var paramProperties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.GetCustomAttribute<ParamsAttribute>() != null)
                .ToList();

            var paramFields = type.GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(f => f.GetCustomAttribute<ParamsAttribute>() != null)
                .ToList();

            foreach (var method in methods)
            {
                var attribute = method.GetCustomAttribute<BenchmarkAttribute>()!;
                var benchmarkInfo = new BenchmarkInfo(type, method, attribute)
                {
                    SetupMethod = setupMethod,
                    CleanupMethod = cleanupMethod
                };

                // Generate parameter sets
                if (paramProperties.Count > 0 || paramFields.Count > 0)
                {
                    benchmarkInfo.ParameterSets = GenerateParameterSets(paramProperties, paramFields);
                }
                else
                {
                    benchmarkInfo.ParameterSets.Add(new ParameterSet());
                }

                benchmarks.Add(benchmarkInfo);
            }

            return benchmarks;
        }

        private List<ParameterSet> GenerateParameterSets(List<PropertyInfo> properties, List<FieldInfo> fields)
        {
            var parameterSets = new List<ParameterSet>();
            var allParams = new List<(string Name, object[] Values)>();

            foreach (var prop in properties)
            {
                var paramsAttr = prop.GetCustomAttribute<ParamsAttribute>()!;
                allParams.Add((prop.Name, paramsAttr.Values));
            }

            foreach (var field in fields)
            {
                var paramsAttr = field.GetCustomAttribute<ParamsAttribute>()!;
                allParams.Add((field.Name, paramsAttr.Values));
            }

            // Generate all combinations
            var combinations = CartesianProduct(allParams);
            foreach (var combination in combinations)
            {
                var paramSet = new ParameterSet();
                foreach (var (name, value) in combination)
                {
                    paramSet.Values[name] = value;
                }
                parameterSets.Add(paramSet);
            }

            return parameterSets;
        }

        private IEnumerable<List<(string Name, object Value)>> CartesianProduct(List<(string Name, object[] Values)> parameters)
        {
            if (!parameters.Any())
            {
                yield return new List<(string Name, object Value)>();
                yield break;
            }

            var first = parameters.First();
            var rest = parameters.Skip(1).ToList();

            foreach (var value in first.Values)
            {
                foreach (var combination in CartesianProduct(rest))
                {
                    var result = new List<(string Name, object Value)> { (first.Name, value) };
                    result.AddRange(combination);
                    yield return result;
                }
            }
        }

        private BenchmarkSummary ExecuteBenchmarks(List<BenchmarkInfo> benchmarks)
        {
            var summary = new BenchmarkSummary();
            
            // Report start
            foreach (var reporter in _reporters)
            {
                reporter.ReportStart(benchmarks);
            }

            foreach (var benchmark in benchmarks)
            {
                foreach (var parameterSet in benchmark.ParameterSets)
                {
                    var result = ExecuteSingleBenchmark(benchmark, parameterSet);
                    summary.Results.Add(result);

                    // Report progress
                    foreach (var reporter in _reporters)
                    {
                        reporter.ReportResult(result);
                    }
                }
            }

            // Calculate statistics and detect outliers
            foreach (var result in summary.Results)
            {
                if (result.IsSuccess && _config.DetectOutliers && result.Measurements.Count >= 5)
                {
                    // Detect and remove outliers
                    var outlierAnalysis = OutlierDetector.DetectOutliersMultiMethod(result.Measurements);
                    
                    if (outlierAnalysis.OutlierPercentage > 0)
                    {
                        Console.WriteLine($"  Detected {outlierAnalysis.ConsensusOutliers.Count} outliers ({outlierAnalysis.OutlierPercentage:F1}%) in {result.DisplayName}");
                        result.Measurements = outlierAnalysis.CleanMeasurements;
                    }
                }
                
                result.Statistics = Statistics.Calculate(result.Measurements);
            }

            // Regression detection if enabled
            if (_config.DetectRegressions)
            {
                Console.WriteLine("\n📊 Performing regression analysis...");
                var regressionAnalysis = _regressionDetector.AnalyzeResults(summary);
                
                if (regressionAnalysis.HasCriticalRegressions)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"❌ CRITICAL: {regressionAnalysis.TotalRegressions} performance regressions detected!");
                    foreach (var regression in regressionAnalysis.Regressions)
                    {
                        Console.WriteLine($"  - {regression.BenchmarkName}: {regression.PercentChange:+0.0}% slower (Severity: {regression.Severity})");
                    }
                    Console.ResetColor();
                }
                
                if (regressionAnalysis.TotalImprovements > 0)
                {
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"✅ {regressionAnalysis.TotalImprovements} performance improvements detected!");
                    Console.ResetColor();
                }
            }

            // Compare with baseline if specified
            if (!string.IsNullOrEmpty(_config.BaselineName))
            {
                Console.WriteLine($"\n📈 Comparing with baseline '{_config.BaselineName}'...");
                try
                {
                    var comparison = _baselineManager.CompareWithBaseline(_config.BaselineName!, summary);
                    Console.WriteLine($"  Average speedup: {comparison.AverageSpeedup:F2}x");
                    Console.WriteLine($"  Improvements: {comparison.TotalImprovements}, Regressions: {comparison.TotalRegressions}");
                    
                    // Export comparison report
                    var reportPath = "baseline_comparison.html";
                    _baselineManager.ExportComparisonReport(comparison, reportPath);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  ⚠️ Failed to compare with baseline: {ex.Message}");
                }
            }

            // Save as baseline if requested
            if (_config.SaveAsBaseline && !string.IsNullOrEmpty(_config.BaselineName))
            {
                Console.WriteLine($"\n💾 Saving results as baseline '{_config.BaselineName}'...");
                _baselineManager.SaveBaseline(_config.BaselineName!, summary);
            }

            // Report summary
            foreach (var reporter in _reporters)
            {
                reporter.ReportSummary(summary);
            }

            // Upload to cloud dashboard if configured
            // Note: CloudConfig is typed as object to avoid circular dependency
            // Actual cloud upload implementation would require casting to proper type
            if (_config.CloudConfig != null)
            {
                try
                {
                    var cloudConfigType = _config.CloudConfig.GetType();
                    var autoUploadProp = cloudConfigType.GetProperty("AutoUpload");
                    if (autoUploadProp != null)
                    {
                        var value = autoUploadProp.GetValue(_config.CloudConfig);
                        if (value is bool autoUpload && autoUpload)
                        {
                            Console.WriteLine("\n☁️ Cloud dashboard upload configured (implementation requires Silvanna.Cloud package)");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"\n⚠️ Failed to process cloud config: {ex.Message}");
                }
            }

            return summary;
        }

        private BenchmarkResult ExecuteSingleBenchmark(BenchmarkInfo benchmarkInfo, ParameterSet parameterSet)
        {
            var result = new BenchmarkResult
            {
                BenchmarkInfo = benchmarkInfo,
                ParameterSet = parameterSet.Values.Count > 0 ? parameterSet : null
            };

            try
            {
                // Create instance and apply parameters
                var instance = benchmarkInfo.CreateInstance();
                parameterSet.Apply(instance, benchmarkInfo.Type);

                // Run setup
                benchmarkInfo.InvokeSetup(instance);

                try
                {
                    // Warmup
                    for (int i = 0; i < _config.WarmupCount; i++)
                    {
                        benchmarkInfo.Invoke(instance);
                    }

                    // Force GC before measurements
                    ForceGarbageCollection();

                    // Actual measurements
                    for (int i = 0; i < _config.IterationCount; i++)
                    {
                        var measurement = MeasureSingleIteration(benchmarkInfo, instance, i);
                        result.Measurements.Add(measurement);
                    }

                    // Memory measurements if enabled
                    if (_config.CollectMemoryStats)
                    {
                        result.MemoryStatistics = MeasureMemory(benchmarkInfo, instance);
                    }
                }
                finally
                {
                    // Run cleanup
                    benchmarkInfo.InvokeCleanup(instance);
                }
            }
            catch (Exception ex)
            {
                result.Error = ex;
            }

            return result;
        }

        private Measurement MeasureSingleIteration(BenchmarkInfo benchmarkInfo, object instance, int iteration)
        {
            // Force GC to reduce noise
            ForceGarbageCollection();
            Thread.Sleep(1); // Let other threads finish

            var stopwatch = Stopwatch.StartNew();
            
            var task = benchmarkInfo.Invoke(instance) as Task;
            if (task != null)
            {
                task.GetAwaiter().GetResult();
            }
            
            stopwatch.Stop();

            return new Measurement
            {
                Iteration = iteration,
                // TotalNanoseconds is available in .NET 7+, calculate manually for older versions
#if NET7_0_OR_GREATER
                ElapsedNanoseconds = stopwatch.Elapsed.TotalNanoseconds,
#else
                ElapsedNanoseconds = stopwatch.Elapsed.TotalMilliseconds * 1_000_000,
#endif
                Operations = benchmarkInfo.OperationsPerInvoke
            };
        }

        private MemoryStatistics MeasureMemory(BenchmarkInfo benchmarkInfo, object instance)
        {
            ForceGarbageCollection();
            
            var gen0Before = GC.CollectionCount(0);
            var gen1Before = GC.CollectionCount(1);
            var gen2Before = GC.CollectionCount(2);
            
#if NET5_0_OR_GREATER
            var allocatedBefore = GC.GetTotalAllocatedBytes(true);
#else
            var allocatedBefore = GC.GetTotalMemory(false);
#endif

            const int operations = 100;
            for (int i = 0; i < operations; i++)
            {
                var task = benchmarkInfo.Invoke(instance) as Task;
                task?.GetAwaiter().GetResult();
            }

            ForceGarbageCollection();
            
#if NET5_0_OR_GREATER
            var allocatedAfter = GC.GetTotalAllocatedBytes(true);
#else
            var allocatedAfter = GC.GetTotalMemory(false);
#endif
            var gen0After = GC.CollectionCount(0);
            var gen1After = GC.CollectionCount(1);
            var gen2After = GC.CollectionCount(2);

            return new MemoryStatistics
            {
                BytesAllocatedPerOperation = (allocatedAfter - allocatedBefore) / operations,
                Gen0CollectionsPer1000 = (gen0After - gen0Before) * 1000.0 / operations,
                Gen1CollectionsPer1000 = (gen1After - gen1Before) * 1000.0 / operations,
                Gen2CollectionsPer1000 = (gen2After - gen2Before) * 1000.0 / operations
            };
        }

        private void ForceGarbageCollection()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    /// <summary>
    /// Summary of all benchmark results.
    /// </summary>
    public class BenchmarkSummary
    {
        /// <summary>
        /// Gets the list of all benchmark results.
        /// </summary>
        public List<BenchmarkResult> Results { get; } = new();

        /// <summary>
        /// Gets the total runtime.
        /// </summary>
        public TimeSpan TotalTime { get; set; }

        /// <summary>
        /// Gets the environment information.
        /// </summary>
        public EnvironmentInfo Environment { get; } = new();
    }

    /// <summary>
    /// Contains information about the runtime environment.
    /// </summary>
    public class EnvironmentInfo
    {
        /// <summary>
        /// Gets the operating system description.
        /// </summary>
        public string OS { get; } = System.Runtime.InteropServices.RuntimeInformation.OSDescription;

        /// <summary>
        /// Gets the processor count.
        /// </summary>
        public int ProcessorCount { get; } = System.Environment.ProcessorCount;

        /// <summary>
        /// Gets the runtime version.
        /// </summary>
        public string Runtime { get; } = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;

        /// <summary>
        /// Gets the machine name.
        /// </summary>
        public string MachineName { get; } = System.Environment.MachineName;
    }
}
