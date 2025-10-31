using System;
using System.Collections.Generic;

namespace Silvanna.Core.Engine
{
    /// <summary>
    /// Represents the result of a benchmark execution.
    /// </summary>
    public class BenchmarkResult
    {
        /// <summary>
        /// Gets or sets the benchmark information.
        /// </summary>
        public BenchmarkInfo BenchmarkInfo { get; set; } = null!;

        /// <summary>
        /// Gets or sets the parameter set used for this execution.
        /// </summary>
        public ParameterSet? ParameterSet { get; set; }

        /// <summary>
        /// Gets or sets the measurements collected during execution.
        /// </summary>
        public List<Measurement> Measurements { get; set; } = new();

        /// <summary>
        /// Gets or sets the statistics calculated from measurements.
        /// </summary>
        public Statistics Statistics { get; set; } = new();

        /// <summary>
        /// Gets or sets memory statistics if available.
        /// </summary>
        public MemoryStatistics? MemoryStatistics { get; set; }

        /// <summary>
        /// Gets or sets any error that occurred during execution.
        /// </summary>
        public Exception? Error { get; set; }

        /// <summary>
        /// Gets a value indicating whether the benchmark execution was successful.
        /// </summary>
        public bool IsSuccess => Error == null;

        /// <summary>
        /// Gets the display name for this result.
        /// </summary>
        public string DisplayName
        {
            get
            {
                var name = BenchmarkInfo.Name;
                if (ParameterSet != null && ParameterSet.Values.Count > 0)
                {
                    name += $"({ParameterSet.DisplayName})";
                }
                return name;
            }
        }
    }

    /// <summary>
    /// Represents a single measurement.
    /// </summary>
    public class Measurement
    {
        /// <summary>
        /// Gets or sets the iteration number.
        /// </summary>
        public int Iteration { get; set; }

        /// <summary>
        /// Gets or sets the elapsed time in nanoseconds.
        /// </summary>
        public double ElapsedNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the operations count.
        /// </summary>
        public long Operations { get; set; }

        /// <summary>
        /// Gets the nanoseconds per operation.
        /// </summary>
        public double NanosecondsPerOperation => Operations > 0 ? ElapsedNanoseconds / Operations : ElapsedNanoseconds;
    }

    /// <summary>
    /// Contains statistical analysis of measurements.
    /// </summary>
    public class Statistics
    {
        /// <summary>
        /// Gets or sets the mean in nanoseconds.
        /// </summary>
        public double Mean { get; set; }

        /// <summary>
        /// Gets or sets the median in nanoseconds.
        /// </summary>
        public double Median { get; set; }

        /// <summary>
        /// Gets or sets the minimum value in nanoseconds.
        /// </summary>
        public double Min { get; set; }

        /// <summary>
        /// Gets or sets the maximum value in nanoseconds.
        /// </summary>
        public double Max { get; set; }

        /// <summary>
        /// Gets or sets the standard deviation.
        /// </summary>
        public double StdDev { get; set; }

        /// <summary>
        /// Gets or sets the standard error.
        /// </summary>
        public double StdError { get; set; }

        /// <summary>
        /// Gets or sets the 95th percentile.
        /// </summary>
        public double P95 { get; set; }

        /// <summary>
        /// Gets or sets the 99th percentile.
        /// </summary>
        public double P99 { get; set; }

        /// <summary>
        /// Gets or sets the operations per second.
        /// </summary>
        public double OpsPerSecond { get; set; }

        /// <summary>
        /// Calculates statistics from measurements.
        /// </summary>
        public static Statistics Calculate(List<Measurement> measurements)
        {
            if (measurements.Count == 0)
                return new Statistics();

            var values = measurements.Select(m => m.NanosecondsPerOperation).OrderBy(v => v).ToList();
            var stats = new Statistics
            {
                Min = values.Min(),
                Max = values.Max(),
                Mean = values.Average()
            };

            // Calculate median
            int mid = values.Count / 2;
            stats.Median = values.Count % 2 == 0
                ? (values[mid - 1] + values[mid]) / 2
                : values[mid];

            // Calculate standard deviation
            double variance = values.Sum(v => Math.Pow(v - stats.Mean, 2)) / values.Count;
            stats.StdDev = Math.Sqrt(variance);

            // Calculate standard error
            stats.StdError = stats.StdDev / Math.Sqrt(values.Count);

            // Calculate percentiles
            stats.P95 = GetPercentile(values, 0.95);
            stats.P99 = GetPercentile(values, 0.99);

            // Calculate operations per second
            stats.OpsPerSecond = 1_000_000_000.0 / stats.Mean;

            return stats;
        }

        private static double GetPercentile(List<double> sortedValues, double percentile)
        {
            int index = (int)Math.Ceiling(percentile * sortedValues.Count) - 1;
            return sortedValues[Math.Min(index, sortedValues.Count - 1)];
        }
    }

    /// <summary>
    /// Contains memory-related statistics.
    /// </summary>
    public class MemoryStatistics
    {
        /// <summary>
        /// Gets or sets the allocated bytes per operation.
        /// </summary>
        public long BytesAllocatedPerOperation { get; set; }

        /// <summary>
        /// Gets or sets the Gen 0 collections per 1000 operations.
        /// </summary>
        public double Gen0CollectionsPer1000 { get; set; }

        /// <summary>
        /// Gets or sets the Gen 1 collections per 1000 operations.
        /// </summary>
        public double Gen1CollectionsPer1000 { get; set; }

        /// <summary>
        /// Gets or sets the Gen 2 collections per 1000 operations.
        /// </summary>
        public double Gen2CollectionsPer1000 { get; set; }
    }
}
