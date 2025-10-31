using System;
using System.Collections.Generic;
using Silvanna.Core.Engine;

namespace Silvanna.Core.Diagnostics
{
    /// <summary>
    /// Interface for custom diagnostic tools that can be plugged into the benchmark execution pipeline.
    /// </summary>
    public interface IDiagnoser
    {
        /// <summary>
        /// Gets the name of the diagnoser.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Gets the description of what this diagnoser measures.
        /// </summary>
        string Description { get; }

        /// <summary>
        /// Called once before any benchmarks are executed.
        /// </summary>
        void Initialize();

        /// <summary>
        /// Called before a specific benchmark starts.
        /// </summary>
        /// <param name="benchmarkInfo">Information about the benchmark to be executed.</param>
        void BeforeBenchmark(BenchmarkInfo benchmarkInfo);

        /// <summary>
        /// Called before each iteration of a benchmark.
        /// </summary>
        /// <param name="iteration">The iteration number.</param>
        void BeforeIteration(int iteration);

        /// <summary>
        /// Called after each iteration of a benchmark.
        /// </summary>
        /// <param name="iteration">The iteration number.</param>
        /// <param name="elapsed">The elapsed time for the iteration.</param>
        void AfterIteration(int iteration, TimeSpan elapsed);

        /// <summary>
        /// Called after a specific benchmark completes.
        /// </summary>
        /// <param name="benchmarkInfo">Information about the completed benchmark.</param>
        void AfterBenchmark(BenchmarkInfo benchmarkInfo);

        /// <summary>
        /// Called once after all benchmarks have been executed.
        /// </summary>
        void Cleanup();

        /// <summary>
        /// Gets the diagnostic data collected.
        /// </summary>
        /// <returns>The diagnostic results.</returns>
        DiagnosticResult GetResults();
    }

    /// <summary>
    /// Represents the results from a diagnostic tool.
    /// </summary>
    public class DiagnosticResult
    {
        /// <summary>
        /// Gets or sets the diagnoser name.
        /// </summary>
        public string DiagnoserName { get; set; } = "";

        /// <summary>
        /// Gets or sets the collected metrics.
        /// </summary>
        public Dictionary<string, object> Metrics { get; set; } = new();

        /// <summary>
        /// Gets or sets detailed data points.
        /// </summary>
        public List<DataPoint> DataPoints { get; set; } = new();

        /// <summary>
        /// Gets or sets any warnings or issues detected.
        /// </summary>
        public List<string> Warnings { get; set; } = new();
    }

    /// <summary>
    /// Represents a single data point collected by a diagnoser.
    /// </summary>
    public class DataPoint
    {
        /// <summary>
        /// Gets or sets the timestamp of the data point.
        /// </summary>
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Gets or sets the metric name.
        /// </summary>
        public string Metric { get; set; } = "";

        /// <summary>
        /// Gets or sets the metric value.
        /// </summary>
        public object Value { get; set; } = new();

        /// <summary>
        /// Gets or sets additional metadata.
        /// </summary>
        public Dictionary<string, object>? Metadata { get; set; }
    }
}
