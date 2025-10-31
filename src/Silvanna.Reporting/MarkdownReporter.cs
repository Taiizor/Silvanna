using Silvanna.Core.Engine;
using Silvanna.Core.Reporting;
using System.Text;

namespace Silvanna.Reporting
{
    /// <summary>
    /// Generates Markdown reports for benchmark results.
    /// </summary>
    public class MarkdownReporter : IReporter
    {
        private readonly string _outputPath;
        private readonly List<BenchmarkResult> _results = [];
        private DateTime _startTime;

        /// <summary>
        /// Initializes a new instance of the <see cref="MarkdownReporter"/> class.
        /// </summary>
        /// <param name="outputPath">The path where the markdown report will be saved.</param>
        public MarkdownReporter(string outputPath = "BenchmarkReport.md")
        {
            _outputPath = outputPath;
        }

        /// <inheritdoc/>
        public void ReportStart(List<BenchmarkInfo> benchmarks)
        {
            _startTime = DateTime.Now;
            _results.Clear();
        }

        /// <inheritdoc/>
        public void ReportResult(BenchmarkResult result)
        {
            _results.Add(result);
        }

        /// <inheritdoc/>
        public void ReportSummary(BenchmarkSummary summary)
        {
            string markdown = GenerateMarkdown(summary);
            File.WriteAllText(_outputPath, markdown);
            Console.WriteLine($"Markdown report saved to: {Path.GetFullPath(_outputPath)}");
        }

        private string GenerateMarkdown(BenchmarkSummary summary)
        {
            StringBuilder sb = new();

            // Header
            sb.AppendLine("# Silvanna Benchmark Report");
            sb.AppendLine();
            sb.AppendLine($"**Generated:** {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();

            // Environment Info
            sb.AppendLine("## Environment Information");
            sb.AppendLine();
            sb.AppendLine("| Property | Value |");
            sb.AppendLine("|----------|-------|");
            sb.AppendLine($"| **OS** | {summary.Environment.OS} |");
            sb.AppendLine($"| **Processor Count** | {summary.Environment.ProcessorCount} |");
            sb.AppendLine($"| **Runtime** | {summary.Environment.Runtime} |");
            sb.AppendLine($"| **Machine** | {summary.Environment.MachineName} |");
            sb.AppendLine();

            // Results by Type
            var groupedResults = summary.Results
                .Where(r => r.IsSuccess)
                .GroupBy(r => r.BenchmarkInfo.Type.Name);

            foreach (var group in groupedResults)
            {
                sb.AppendLine($"## {group.Key}");
                sb.AppendLine();

                bool hasMemory = group.Any(r => r.MemoryStatistics != null);
                var baseline = group.FirstOrDefault(r => r.BenchmarkInfo.IsBaseline);

                // Table header
                sb.Append("| Method | Mean | Error | StdDev | Median |");
                if (baseline != null)
                {
                    sb.Append(" Ratio |");
                }

                sb.Append(" Ops/Sec |");
                if (hasMemory)
                {
                    sb.Append(" Allocated | Gen0 | Gen1 | Gen2 |");
                }

                sb.AppendLine();

                // Separator
                sb.Append("|--------|------|-------|--------|--------|");
                if (baseline != null)
                {
                    sb.Append("-------|");
                }

                sb.Append("---------|");
                if (hasMemory)
                {
                    sb.Append("-----------|------|------|------|");
                }

                sb.AppendLine();

                // Data rows
                foreach (var result in group.OrderBy(r => r.Statistics.Mean))
                {
                    sb.Append($"| **{result.DisplayName}** ");
                    if (result.BenchmarkInfo.IsBaseline)
                    {
                        sb.Append("🏆 ");
                    }

                    sb.Append($"| {FormatTime(result.Statistics.Mean)} ");
                    sb.Append($"| {FormatTime(result.Statistics.StdError)} ");
                    sb.Append($"| {FormatTime(result.Statistics.StdDev)} ");
                    sb.Append($"| {FormatTime(result.Statistics.Median)} ");

                    if (baseline != null)
                    {
                        double ratio = baseline == result ? 1.0 : result.Statistics.Mean / baseline.Statistics.Mean;
                        sb.Append($"| {ratio:F2}x ");
                    }

                    sb.Append($"| {result.Statistics.OpsPerSecond:N0} ");

                    if (hasMemory)
                    {
                        if (result.MemoryStatistics != null)
                        {
                            sb.Append($"| {FormatBytes(result.MemoryStatistics.BytesAllocatedPerOperation)} ");
                            sb.Append($"| {result.MemoryStatistics.Gen0CollectionsPer1000:F1} ");
                            sb.Append($"| {result.MemoryStatistics.Gen1CollectionsPer1000:F1} ");
                            sb.Append($"| {result.MemoryStatistics.Gen2CollectionsPer1000:F1} ");
                        }
                        else
                        {
                            sb.Append("| - | - | - | - ");
                        }
                    }

                    sb.AppendLine("|");
                }

                sb.AppendLine();

                // Add legend
                if (baseline != null)
                {
                    sb.AppendLine("> 🏆 **Baseline** benchmark for ratio calculations");
                    sb.AppendLine();
                }

                // Add insights
                var fastest = group.OrderBy(r => r.Statistics.Mean).First();
                var slowest = group.OrderBy(r => r.Statistics.Mean).Last();

                if (fastest != slowest)
                {
                    double speedup = slowest.Statistics.Mean / fastest.Statistics.Mean;
                    sb.AppendLine("### Insights");
                    sb.AppendLine();
                    sb.AppendLine($"- **Fastest:** `{fastest.DisplayName}` ({FormatTime(fastest.Statistics.Mean)})");
                    sb.AppendLine($"- **Slowest:** `{slowest.DisplayName}` ({FormatTime(slowest.Statistics.Mean)})");
                    sb.AppendLine($"- **Speed difference:** {speedup:F1}x");

                    if (hasMemory)
                    {
                        var leastMemory = group
                            .Where(r => r.MemoryStatistics != null)
                            .OrderBy(r => r.MemoryStatistics!.BytesAllocatedPerOperation)
                            .FirstOrDefault();

                        var mostMemory = group
                            .Where(r => r.MemoryStatistics != null)
                            .OrderBy(r => r.MemoryStatistics!.BytesAllocatedPerOperation)
                            .LastOrDefault();

                        if (leastMemory != null && mostMemory != null && leastMemory != mostMemory)
                        {
                            sb.AppendLine($"- **Least allocations:** `{leastMemory.DisplayName}` ({FormatBytes(leastMemory.MemoryStatistics!.BytesAllocatedPerOperation)})");
                            sb.AppendLine($"- **Most allocations:** `{mostMemory.DisplayName}` ({FormatBytes(mostMemory.MemoryStatistics!.BytesAllocatedPerOperation)})");
                        }
                    }

                    sb.AppendLine();
                }
            }

            // Errors if any
            List<BenchmarkResult> errors = summary.Results.Where(r => !r.IsSuccess).ToList();
            if (errors.Any())
            {
                sb.AppendLine("## ⚠️ Errors");
                sb.AppendLine();
                foreach (var error in errors)
                {
                    sb.AppendLine($"- **{error.DisplayName}:** {error.Error?.Message}");
                }
                sb.AppendLine();
            }

            // Footer
            sb.AppendLine("---");
            sb.AppendLine();
            sb.AppendLine("*Generated by [Silvanna](https://github.com/yourusername/silvanna) - High-Performance .NET Benchmarking Library*");

            return sb.ToString();
        }

        private string FormatTime(double nanoseconds)
        {
            if (nanoseconds < 1_000)
            {
                return $"{nanoseconds:F1} ns";
            }
            else if (nanoseconds < 1_000_000)
            {
                return $"{nanoseconds / 1_000:F3} μs";
            }
            else if (nanoseconds < 1_000_000_000)
            {
                return $"{nanoseconds / 1_000_000:F3} ms";
            }
            else
            {
                return $"{nanoseconds / 1_000_000_000:F3} s";
            }
        }

        private string FormatBytes(long bytes)
        {
            if (bytes == 0)
            {
                return "0 B";
            }
            else if (bytes < 1024)
            {
                return $"{bytes} B";
            }
            else if (bytes < 1024 * 1024)
            {
                return $"{bytes / 1024.0:F1} KB";
            }
            else if (bytes < 1024 * 1024 * 1024)
            {
                return $"{bytes / (1024.0 * 1024.0):F1} MB";
            }
            else
            {
                return $"{bytes / (1024.0 * 1024.0 * 1024.0):F1} GB";
            }
        }
    }
}
