using System;
using System.Collections.Generic;

namespace Silvanna.Core.Configuration
{
    /// <summary>
    /// Configuration for benchmark execution.
    /// </summary>
    public class BenchmarkConfig
    {
        /// <summary>
        /// Gets or sets the number of warmup iterations.
        /// </summary>
        public int WarmupCount { get; set; } = 5;

        /// <summary>
        /// Gets or sets the number of measurement iterations.
        /// </summary>
        public int IterationCount { get; set; } = 20;

        /// <summary>
        /// Gets or sets whether to collect memory statistics.
        /// </summary>
        public bool CollectMemoryStats { get; set; } = true;

        /// <summary>
        /// Gets or sets the minimum iteration time in milliseconds.
        /// </summary>
        public int MinIterationTimeMs { get; set; } = 100;

        /// <summary>
        /// Gets or sets the maximum iteration time in milliseconds.
        /// </summary>
        public int MaxIterationTimeMs { get; set; } = 10000;

        /// <summary>
        /// Gets or sets whether to run benchmarks in process isolation.
        /// </summary>
        public bool ProcessIsolation { get; set; } = false;

        /// <summary>
        /// Gets or sets the confidence level for statistical analysis.
        /// </summary>
        public double ConfidenceLevel { get; set; } = 0.95;

        /// <summary>
        /// Gets or sets whether to detect outliers.
        /// </summary>
        public bool DetectOutliers { get; set; } = true;

        /// <summary>
        /// Gets or sets whether to detect regressions.
        /// </summary>
        public bool DetectRegressions { get; set; } = true;

        /// <summary>
        /// Gets or sets the baseline name for comparison.
        /// </summary>
        public string? BaselineName { get; set; }

        /// <summary>
        /// Gets or sets whether to save results as baseline.
        /// </summary>
        public bool SaveAsBaseline { get; set; } = false;

        /// <summary>
        /// Gets or sets the cloud dashboard configuration.
        /// </summary>
        public object? CloudConfig { get; set; }

        /// <summary>
        /// Gets or sets the run strategy.
        /// </summary>
        public RunStrategy RunStrategy { get; set; } = RunStrategy.Throughput;

        /// <summary>
        /// Gets the default configuration.
        /// </summary>
        public static BenchmarkConfig Default => new();

        /// <summary>
        /// Creates a configuration builder.
        /// </summary>
        /// <returns>A new configuration builder.</returns>
        public static BenchmarkConfigBuilder CreateBuilder()
        {
            return new BenchmarkConfigBuilder();
        }
    }

    /// <summary>
    /// Specifies the strategy for running benchmarks.
    /// </summary>
    public enum RunStrategy
    {
        /// <summary>
        /// Optimize for throughput measurements.
        /// </summary>
        Throughput,

        /// <summary>
        /// Optimize for latency measurements.
        /// </summary>
        Latency,

        /// <summary>
        /// Cold start measurements.
        /// </summary>
        ColdStart,

        /// <summary>
        /// Monitor memory allocation patterns.
        /// </summary>
        Monitoring
    }

    /// <summary>
    /// Builder for creating benchmark configurations.
    /// </summary>
    public class BenchmarkConfigBuilder
    {
        private readonly BenchmarkConfig _config = new();
        private readonly List<Type> _diagnosers = new();
        private readonly List<Type> _reporters = new();

        /// <summary>
        /// Sets the warmup count.
        /// </summary>
        public BenchmarkConfigBuilder WithWarmupCount(int count)
        {
            _config.WarmupCount = count;
            return this;
        }

        /// <summary>
        /// Sets the iteration count.
        /// </summary>
        public BenchmarkConfigBuilder WithIterationCount(int count)
        {
            _config.IterationCount = count;
            return this;
        }

        /// <summary>
        /// Enables or disables memory statistics collection.
        /// </summary>
        public BenchmarkConfigBuilder WithMemoryStats(bool collect = true)
        {
            _config.CollectMemoryStats = collect;
            return this;
        }

        /// <summary>
        /// Sets the run strategy.
        /// </summary>
        public BenchmarkConfigBuilder WithRunStrategy(RunStrategy strategy)
        {
            _config.RunStrategy = strategy;
            return this;
        }

        /// <summary>
        /// Enables process isolation.
        /// </summary>
        public BenchmarkConfigBuilder WithProcessIsolation(bool enable = true)
        {
            _config.ProcessIsolation = enable;
            return this;
        }

        /// <summary>
        /// Adds a diagnoser.
        /// </summary>
        public BenchmarkConfigBuilder AddDiagnoser<T>() where T : class
        {
            _diagnosers.Add(typeof(T));
            return this;
        }

        /// <summary>
        /// Adds a reporter.
        /// </summary>
        public BenchmarkConfigBuilder AddReporter<T>() where T : class
        {
            _reporters.Add(typeof(T));
            return this;
        }

        /// <summary>
        /// Sets the confidence level for statistical analysis.
        /// </summary>
        public BenchmarkConfigBuilder WithConfidenceLevel(double level)
        {
            if (level <= 0 || level >= 1)
                throw new ArgumentOutOfRangeException(nameof(level), "Confidence level must be between 0 and 1.");
            
            _config.ConfidenceLevel = level;
            return this;
        }

        /// <summary>
        /// Builds the configuration.
        /// </summary>
        public BenchmarkConfig Build()
        {
            return _config;
        }
    }
}
