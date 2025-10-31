using Silvanna.Core.Engine;
using System.Text;

namespace Silvanna.Core.Reporting
{
    /// <summary>
    /// Reports benchmark results to the console.
    /// </summary>
    public class ConsoleReporter : IReporter
    {
        private DateTime _startTime;
        private int _completedCount;
        private int _totalCount;

        /// <summary>
        /// Called when benchmark execution starts.
        /// </summary>
        public void ReportStart(List<BenchmarkInfo> benchmarks)
        {
            _startTime = DateTime.Now;
            _completedCount = 0;
            _totalCount = benchmarks.Sum(b => b.ParameterSets.Count);

            Console.WriteLine();
            Console.WriteLine("// ***** Silvanna Benchmark Runner *****");
            Console.WriteLine($"// ** Start Time: {_startTime:yyyy-MM-dd HH:mm:ss}");
            Console.WriteLine($"// ** Benchmarks: {benchmarks.Count}");
            Console.WriteLine($"// ** Total Runs: {_totalCount}");
            Console.WriteLine();
        }

        /// <summary>
        /// Called when a single benchmark result is available.
        /// </summary>
        public void ReportResult(BenchmarkResult result)
        {
            _completedCount++;
            double progress = (double)_completedCount / _totalCount * 100;

            if (result.IsSuccess)
            {
                Console.Write($"\r[{progress:00.0}%] Running: {result.DisplayName,-50}");
            }
            else
            {
                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"ERROR in {result.DisplayName}: {result.Error?.Message}");
                Console.ResetColor();
            }
        }

        /// <summary>
        /// Called when all benchmarks have completed.
        /// </summary>
        public void ReportSummary(BenchmarkSummary summary)
        {
            Console.WriteLine();
            Console.WriteLine();

            DateTime endTime = DateTime.Now;
            TimeSpan duration = endTime - _startTime;

            Console.WriteLine("// ***** Benchmark Results *****");
            Console.WriteLine($"// ** End Time: {endTime:yyyy-MM-dd HH:mm:ss}");
            Console.WriteLine($"// ** Duration: {duration.TotalSeconds:F2} seconds");
            Console.WriteLine();

            // Group results by type
            IEnumerable<IGrouping<Type, BenchmarkResult>> groupedResults = summary.Results
                .Where(r => r.IsSuccess)
                .GroupBy(r => r.BenchmarkInfo.Type);

            foreach (IGrouping<Type, BenchmarkResult>? group in groupedResults)
            {
                Console.WriteLine($"// ** {group.Key.Name} **");
                Console.WriteLine();

                PrintResultTable(group.ToList());
                Console.WriteLine();
            }

            // Print environment info
            Console.WriteLine("// ***** Environment Information *****");
            Console.WriteLine($"// ** OS: {summary.Environment.OS}");
            Console.WriteLine($"// ** Processor Count: {summary.Environment.ProcessorCount}");
            Console.WriteLine($"// ** Runtime: {summary.Environment.Runtime}");
            Console.WriteLine($"// ** Machine: {summary.Environment.MachineName}");
            Console.WriteLine();

            // Print errors if any
            var errors = summary.Results.Where(r => !r.IsSuccess).ToList();
            if (errors.Any())
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("// ***** Errors *****");
                foreach (BenchmarkResult? error in errors)
                {
                    Console.WriteLine($"// {error.DisplayName}: {error.Error?.Message}");
                }
                Console.ResetColor();
                Console.WriteLine();
            }
        }

        private void PrintResultTable(List<BenchmarkResult> results)
        {
            if (!results.Any())
            {
                return;
            }

            // Prepare data
            var rows = new List<TableRow>();
            BenchmarkResult? baseline = results.FirstOrDefault(r => r.BenchmarkInfo.IsBaseline);

            foreach (BenchmarkResult result in results)
            {
                var row = new TableRow
                {
                    Method = result.DisplayName,
                    Mean = FormatTime(result.Statistics.Mean),
                    Error = FormatTime(result.Statistics.StdError),
                    StdDev = FormatTime(result.Statistics.StdDev),
                    Median = FormatTime(result.Statistics.Median),
                    Ratio = "1.00"
                };

                if (baseline != null && baseline != result)
                {
                    row.Ratio = (result.Statistics.Mean / baseline.Statistics.Mean).ToString("F2");
                }

                if (result.MemoryStatistics != null)
                {
                    row.Allocated = FormatBytes(result.MemoryStatistics.BytesAllocatedPerOperation);
                    row.Gen0 = result.MemoryStatistics.Gen0CollectionsPer1000.ToString("F1");
                    row.Gen1 = result.MemoryStatistics.Gen1CollectionsPer1000.ToString("F1");
                    row.Gen2 = result.MemoryStatistics.Gen2CollectionsPer1000.ToString("F1");
                }

                rows.Add(row);
            }

            // Calculate column widths
            int methodWidth = Math.Max(8, rows.Max(r => r.Method.Length) + 2);
            bool hasMemory = results.Any(r => r.MemoryStatistics != null);

            // Print header
            var header = new StringBuilder();
            header.Append($"| {"Method".PadRight(methodWidth)}");
            header.Append($"| {"Mean",12} ");
            header.Append($"| {"Error",12} ");
            header.Append($"| {"StdDev",12} ");
            header.Append($"| {"Median",12} ");
            header.Append($"| {"Ratio",6} ");

            if (hasMemory)
            {
                header.Append($"| {"Allocated",10} ");
                header.Append($"| {"Gen0",6} ");
                header.Append($"| {"Gen1",6} ");
                header.Append($"| {"Gen2",6} ");
            }

            header.Append("|");
            Console.WriteLine(header);

            // Print separator
            var separator = new StringBuilder();
            separator.Append($"|{new string('-', methodWidth + 2)}");
            separator.Append($"|{new string('-', 14)}");
            separator.Append($"|{new string('-', 14)}");
            separator.Append($"|{new string('-', 14)}");
            separator.Append($"|{new string('-', 14)}");
            separator.Append($"|{new string('-', 8)}");

            if (hasMemory)
            {
                separator.Append($"|{new string('-', 12)}");
                separator.Append($"|{new string('-', 8)}");
                separator.Append($"|{new string('-', 8)}");
                separator.Append($"|{new string('-', 8)}");
            }

            separator.Append("|");
            Console.WriteLine(separator);

            // Print rows
            foreach (TableRow row in rows)
            {
                var line = new StringBuilder();
                line.Append($"| {row.Method.PadRight(methodWidth)}");
                line.Append($"| {row.Mean,12} ");
                line.Append($"| {row.Error,12} ");
                line.Append($"| {row.StdDev,12} ");
                line.Append($"| {row.Median,12} ");
                line.Append($"| {row.Ratio,6} ");

                if (hasMemory)
                {
                    line.Append($"| {row.Allocated,10} ");
                    line.Append($"| {row.Gen0,6} ");
                    line.Append($"| {row.Gen1,6} ");
                    line.Append($"| {row.Gen2,6} ");
                }

                line.Append("|");
                Console.WriteLine(line);
            }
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

        private class TableRow
        {
            public string Method { get; set; } = "";
            public string Mean { get; set; } = "";
            public string Error { get; set; } = "";
            public string StdDev { get; set; } = "";
            public string Median { get; set; } = "";
            public string Ratio { get; set; } = "";
            public string Allocated { get; set; } = "-";
            public string Gen0 { get; set; } = "-";
            public string Gen1 { get; set; } = "-";
            public string Gen2 { get; set; } = "-";
        }
    }
}
