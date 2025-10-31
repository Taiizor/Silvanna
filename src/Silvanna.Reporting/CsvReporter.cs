using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Silvanna.Core.Engine;
using Silvanna.Core.Reporting;

namespace Silvanna.Reporting
{
    /// <summary>
    /// Generates CSV reports for benchmark results, ideal for Excel and data analysis.
    /// </summary>
    public class CsvReporter : IReporter
    {
        private readonly string _outputPath;
        private readonly bool _includeRawMeasurements;
        private readonly CultureInfo _culture;
        private readonly List<BenchmarkResult> _results = new();
        private DateTime _startTime;

        /// <summary>
        /// Initializes a new instance of the <see cref="CsvReporter"/> class.
        /// </summary>
        /// <param name="outputPath">The path where the CSV report will be saved.</param>
        /// <param name="includeRawMeasurements">Whether to include raw measurement data.</param>
        public CsvReporter(string outputPath = "BenchmarkResults.csv", bool includeRawMeasurements = false)
        {
            _outputPath = outputPath;
            _includeRawMeasurements = includeRawMeasurements;
            _culture = CultureInfo.InvariantCulture;
        }

        /// <inheritdoc/>
        public void ReportStart(List<BenchmarkInfo> benchmarks)
        {
            _startTime = DateTime.UtcNow;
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
            GenerateCsvReport(summary);
            Console.WriteLine($"CSV report saved to: {Path.GetFullPath(_outputPath)}");
            
            if (_includeRawMeasurements)
            {
                GenerateRawMeasurementsReport(summary);
            }
        }

        private void GenerateCsvReport(BenchmarkSummary summary)
        {
            using var writer = new StreamWriter(_outputPath, false, Encoding.UTF8);
            
            // Write header
            var headers = new List<string>
            {
                "Type", "Method", "Parameters",
                "Mean (ns)", "Median (ns)", "Min (ns)", "Max (ns)",
                "StdDev", "StdError", "P95", "P99",
                "Ops/Sec", "Is Baseline", "Ratio to Baseline",
                "Allocated (bytes)", "Gen0/1000", "Gen1/1000", "Gen2/1000",
                "Status", "Error"
            };
            writer.WriteLine(string.Join(",", headers));

            // Group results for baseline calculation
            var groupedResults = summary.Results
                .Where(r => r.IsSuccess)
                .GroupBy(r => r.BenchmarkInfo.Type.FullName ?? r.BenchmarkInfo.Type.Name)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var kvp in groupedResults)
            {
                var typeName = kvp.Key;
                var typeResults = kvp.Value;
                var baseline = typeResults.FirstOrDefault(r => r.BenchmarkInfo.IsBaseline && r.IsSuccess);
                
                foreach (var result in typeResults)
                {
                    var row = new List<string>
                    {
                        EscapeCsvField(typeName),
                        EscapeCsvField(result.BenchmarkInfo.Method.Name),
                        EscapeCsvField(result.ParameterSet?.DisplayName ?? "None")
                    };

                    if (result.IsSuccess)
                    {
                        row.Add(FormatDouble(result.Statistics.Mean));
                        row.Add(FormatDouble(result.Statistics.Median));
                        row.Add(FormatDouble(result.Statistics.Min));
                        row.Add(FormatDouble(result.Statistics.Max));
                        row.Add(FormatDouble(result.Statistics.StdDev));
                        row.Add(FormatDouble(result.Statistics.StdError));
                        row.Add(FormatDouble(result.Statistics.P95));
                        row.Add(FormatDouble(result.Statistics.P99));
                        row.Add(FormatDouble(result.Statistics.OpsPerSecond));
                        row.Add(result.BenchmarkInfo.IsBaseline ? "Yes" : "No");
                        
                        // Ratio to baseline
                        if (baseline != null && baseline != result)
                        {
                            var ratio = result.Statistics.Mean / baseline.Statistics.Mean;
                            row.Add(FormatDouble(ratio));
                        }
                        else
                        {
                            row.Add(result.BenchmarkInfo.IsBaseline ? "1.00" : "N/A");
                        }

                        // Memory statistics
                        if (result.MemoryStatistics != null)
                        {
                            row.Add(result.MemoryStatistics.BytesAllocatedPerOperation.ToString());
                            row.Add(FormatDouble(result.MemoryStatistics.Gen0CollectionsPer1000));
                            row.Add(FormatDouble(result.MemoryStatistics.Gen1CollectionsPer1000));
                            row.Add(FormatDouble(result.MemoryStatistics.Gen2CollectionsPer1000));
                        }
                        else
                        {
                            row.AddRange(new[] { "0", "0", "0", "0" });
                        }

                        row.Add("Success");
                        row.Add("");
                    }
                    else
                    {
                        // Fill with empty values for failed benchmarks
                        row.AddRange(Enumerable.Repeat("", 14));
                        row.Add("Failed");
                        row.Add(EscapeCsvField(result.Error?.Message ?? "Unknown error"));
                    }

                    writer.WriteLine(string.Join(",", row));
                }
            }

            // Write summary section
            writer.WriteLine();
            writer.WriteLine("Summary");
            writer.WriteLine($"Generated,{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
            writer.WriteLine($"Total Benchmarks,{summary.Results.Count}");
            writer.WriteLine($"Successful,{summary.Results.Count(r => r.IsSuccess)}");
            writer.WriteLine($"Failed,{summary.Results.Count(r => !r.IsSuccess)}");
            writer.WriteLine($"Duration (seconds),{(DateTime.UtcNow - _startTime).TotalSeconds:F2}");
            writer.WriteLine();
            writer.WriteLine("Environment");
            writer.WriteLine($"OS,{EscapeCsvField(summary.Environment.OS)}");
            writer.WriteLine($"Processor Count,{summary.Environment.ProcessorCount}");
            writer.WriteLine($"Runtime,{EscapeCsvField(summary.Environment.Runtime)}");
            writer.WriteLine($"Machine,{EscapeCsvField(summary.Environment.MachineName)}");
        }

        private void GenerateRawMeasurementsReport(BenchmarkSummary summary)
        {
            var rawDataPath = Path.Combine(
                Path.GetDirectoryName(_outputPath) ?? "",
                Path.GetFileNameWithoutExtension(_outputPath) + "_raw.csv");

            using var writer = new StreamWriter(rawDataPath, false, Encoding.UTF8);
            
            // Write header
            writer.WriteLine("Type,Method,Parameters,Iteration,ElapsedNanoseconds,Operations,NanosecondsPerOperation");

            foreach (var result in summary.Results.Where(r => r.IsSuccess))
            {
                var typeName = EscapeCsvField(result.BenchmarkInfo.Type.FullName ?? "");
                var methodName = EscapeCsvField(result.BenchmarkInfo.Method.Name);
                var parameters = EscapeCsvField(result.ParameterSet?.DisplayName ?? "None");

                foreach (var measurement in result.Measurements)
                {
                    writer.WriteLine($"{typeName},{methodName},{parameters},{measurement.Iteration}," +
                        $"{FormatDouble(measurement.ElapsedNanoseconds)},{measurement.Operations}," +
                        $"{FormatDouble(measurement.NanosecondsPerOperation)}");
                }
            }

            Console.WriteLine($"Raw measurements saved to: {Path.GetFullPath(rawDataPath)}");
        }

        private string EscapeCsvField(string field)
        {
            if (field.Contains(',') || field.Contains('"') || field.Contains('\n') || field.Contains('\r'))
            {
                return $"\"{field.Replace("\"", "\"\"")}\"";
            }
            return field;
        }

        private string FormatDouble(double value)
        {
            return value.ToString("G", _culture);
        }
    }
}
