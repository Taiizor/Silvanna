using System;

namespace Silvanna.Attributes
{
    /// <summary>
    /// Marks a method as a benchmark to be executed and measured.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class BenchmarkAttribute : Attribute
    {
        /// <summary>
        /// Gets or sets a value indicating whether this benchmark is the baseline for comparison.
        /// </summary>
        public bool Baseline { get; set; }

        /// <summary>
        /// Gets or sets the description of the benchmark.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the operation count for throughput calculations.
        /// </summary>
        public long OperationsPerInvoke { get; set; } = 1;

        /// <summary>
        /// Initializes a new instance of the <see cref="BenchmarkAttribute"/> class.
        /// </summary>
        public BenchmarkAttribute()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="BenchmarkAttribute"/> class with a description.
        /// </summary>
        /// <param name="description">The description of the benchmark.</param>
        public BenchmarkAttribute(string description)
        {
            Description = description;
        }
    }
}
