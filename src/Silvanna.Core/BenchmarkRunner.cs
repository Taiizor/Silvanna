using Silvanna.Attributes;
using Silvanna.Core.Analysis;
using Silvanna.Core.Baseline;
using Silvanna.Core.Configuration;
using Silvanna.Core.Diagnostics;
using Silvanna.Core.Engine;
using Silvanna.Core.Engine.ProcessIsolation;
using Silvanna.Core.Reporting;
using System.Diagnostics;
using System.Reflection;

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
            _reporters = [new ConsoleReporter()];
            _diagnosers = [];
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
            List<BenchmarkInfo> benchmarks = DiscoverBenchmarks(type);
            return ExecuteBenchmarks(benchmarks);
        }

        /// <summary>
        /// Runs all benchmarks in the specified assembly.
        /// </summary>
        /// <param name="assembly">The assembly containing benchmarks.</param>
        /// <returns>A summary of benchmark results.</returns>
        public BenchmarkSummary RunBenchmarks(Assembly assembly)
        {
            IEnumerable<Type> types = assembly.GetTypes()
                .Where(t => t.GetCustomAttribute<SimpleBenchmarkAttribute>() != null);

            List<BenchmarkInfo> allBenchmarks = [];
            foreach (Type? type in types)
            {
                allBenchmarks.AddRange(DiscoverBenchmarks(type));
            }

            return ExecuteBenchmarks(allBenchmarks);
        }

        private List<BenchmarkInfo> DiscoverBenchmarks(Type type)
        {
            List<BenchmarkInfo> benchmarks = [];

            // Check if type has SimpleBenchmark attribute
            SimpleBenchmarkAttribute classAttribute = type.GetCustomAttribute<SimpleBenchmarkAttribute>();
            if (classAttribute?.Skip == true)
            {
                return benchmarks;
            }

            // Find all benchmark methods
            IEnumerable<MethodInfo> methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.GetCustomAttribute<BenchmarkAttribute>() != null);

            // Find setup and cleanup methods
            MethodInfo setupMethod = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.GetCustomAttribute<GlobalSetupAttribute>() != null);

            MethodInfo cleanupMethod = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.GetCustomAttribute<GlobalCleanupAttribute>() != null);

            // Find parameters
            List<PropertyInfo> paramProperties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.GetCustomAttribute<ParamsAttribute>() != null)
                .ToList();

            List<FieldInfo> paramFields = type.GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(f => f.GetCustomAttribute<ParamsAttribute>() != null)
                .ToList();

            foreach (MethodInfo? method in methods)
            {
                BenchmarkAttribute attribute = method.GetCustomAttribute<BenchmarkAttribute>()!;
                BenchmarkInfo benchmarkInfo = new(type, method, attribute)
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
            List<ParameterSet> parameterSets = [];
            List<(string Name, object[] Values)> allParams = [];

            foreach (PropertyInfo prop in properties)
            {
                ParamsAttribute paramsAttr = prop.GetCustomAttribute<ParamsAttribute>()!;
                allParams.Add((prop.Name, paramsAttr.Values));
            }

            foreach (FieldInfo field in fields)
            {
                ParamsAttribute paramsAttr = field.GetCustomAttribute<ParamsAttribute>()!;
                allParams.Add((field.Name, paramsAttr.Values));
            }

            // Generate all combinations
            IEnumerable<List<(string Name, object Value)>> combinations = CartesianProduct(allParams);
            foreach (List<(string Name, object Value)> combination in combinations)
            {
                ParameterSet paramSet = new();
                foreach ((string? name, object? value) in combination)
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

            (string Name, object[] Values) first = parameters.First();
            List<(string Name, object[] Values)> rest = parameters.Skip(1).ToList();

            foreach (var value in first.Values)
            {
                foreach (List<(string Name, object Value)> combination in CartesianProduct(rest))
                {
                    List<(string Name, object Value)> result = [(first.Name, value), .. combination];
                    yield return result;
                }
            }
        }

        private BenchmarkSummary ExecuteBenchmarks(List<BenchmarkInfo> benchmarks)
        {
            BenchmarkSummary summary = new();

            // Report start
            foreach (IReporter reporter in _reporters)
            {
                reporter.ReportStart(benchmarks);
            }

            foreach (BenchmarkInfo benchmark in benchmarks)
            {
                foreach (ParameterSet parameterSet in benchmark.ParameterSets)
                {
                    BenchmarkResult result = ExecuteSingleBenchmark(benchmark, parameterSet);
                    summary.Results.Add(result);

                    // Report progress
                    foreach (IReporter reporter in _reporters)
                    {
                        reporter.ReportResult(result);
                    }
                }
            }

            // Calculate statistics and detect outliers
            foreach (BenchmarkResult result in summary.Results)
            {
                if (result.IsSuccess && _config.DetectOutliers && result.Measurements.Count >= 5)
                {
                    // Detect and remove outliers
                    CombinedOutlierAnalysis outlierAnalysis = OutlierDetector.DetectOutliersMultiMethod(result.Measurements);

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
                RegressionAnalysis regressionAnalysis = _regressionDetector.AnalyzeResults(summary);

                if (regressionAnalysis.HasCriticalRegressions)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"❌ CRITICAL: {regressionAnalysis.TotalRegressions} performance regressions detected!");
                    foreach (RegressionInfo regression in regressionAnalysis.Regressions)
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
                    BaselineComparison comparison = _baselineManager.CompareWithBaseline(_config.BaselineName!, summary);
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
            foreach (IReporter reporter in _reporters)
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
                    Type cloudConfigType = _config.CloudConfig.GetType();
                    PropertyInfo autoUploadProp = cloudConfigType.GetProperty("AutoUpload");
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
            BenchmarkResult result = new()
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
                        Measurement measurement = MeasureSingleIteration(benchmarkInfo, instance, i);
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

            Stopwatch stopwatch = Stopwatch.StartNew();

            if (benchmarkInfo.Invoke(instance) is Task task)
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
                Task? task = benchmarkInfo.Invoke(instance) as Task;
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
        public List<BenchmarkResult> Results { get; } = [];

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
