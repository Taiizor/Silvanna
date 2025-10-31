using System.Collections.Generic;
using Silvanna.Core.Engine;

namespace Silvanna.Core.Reporting
{
    /// <summary>
    /// Interface for benchmark result reporters.
    /// </summary>
    public interface IReporter
    {
        /// <summary>
        /// Called when benchmark execution starts.
        /// </summary>
        /// <param name="benchmarks">The benchmarks that will be executed.</param>
        void ReportStart(List<BenchmarkInfo> benchmarks);

        /// <summary>
        /// Called when a single benchmark result is available.
        /// </summary>
        /// <param name="result">The benchmark result.</param>
        void ReportResult(BenchmarkResult result);

        /// <summary>
        /// Called when all benchmarks have completed.
        /// </summary>
        /// <param name="summary">The benchmark summary.</param>
        void ReportSummary(BenchmarkSummary summary);
    }
}
