using Silvanna.Core.Engine;
using Silvanna.Core.Reporting;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Silvanna.Reporting
{
    /// <summary>
    /// Generates JSON reports for benchmark results, ideal for CI/CD integration.
    /// </summary>
    public class JsonReporter : IReporter
    {
        private readonly string _outputPath;
        private readonly JsonSerializerOptions _jsonOptions;
        private readonly List<BenchmarkResult> _results = [];
        private DateTime _startTime;
        private DateTime _endTime;

        /// <summary>
        /// Initializes a new instance of the <see cref="JsonReporter"/> class.
        /// </summary>
        /// <param name="outputPath">The path where the JSON report will be saved.</param>
        public JsonReporter(string outputPath = "BenchmarkResults.json")
        {
            _outputPath = outputPath;
            _jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
            };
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
            _endTime = DateTime.UtcNow;
            BenchmarkJsonReport report = GenerateJsonReport(summary);
            string json = JsonSerializer.Serialize(report, _jsonOptions);

            File.WriteAllText(_outputPath, json);
            Console.WriteLine($"JSON report saved to: {Path.GetFullPath(_outputPath)}");
        }

        private BenchmarkJsonReport GenerateJsonReport(BenchmarkSummary summary)
        {
            var report = new BenchmarkJsonReport
            {
                Version = "1.0",
                Generator = "Silvanna",
                Timestamp = _startTime,
                Duration = (_endTime - _startTime).TotalMilliseconds,
                Environment = new EnvironmentInfo
                {
                    OS = summary.Environment.OS,
                    ProcessorCount = summary.Environment.ProcessorCount,
                    Runtime = summary.Environment.Runtime,
                    MachineName = summary.Environment.MachineName,
                    Architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString()
                },
                Summary = new SummaryInfo
                {
                    TotalBenchmarks = _results.Count,
                    SuccessfulBenchmarks = _results.Count(r => r.IsSuccess),
                    FailedBenchmarks = _results.Count(r => !r.IsSuccess),
                    TotalDuration = (_endTime - _startTime).TotalSeconds
                },
                Benchmarks = []
            };

            // Group results by type and method
            IEnumerable<IGrouping<string, BenchmarkResult>> groupedResults = summary.Results
                .GroupBy(r => r.BenchmarkInfo.Type.FullName);

            foreach (IGrouping<string, BenchmarkResult>? typeGroup in groupedResults)
            {
                foreach (BenchmarkResult? result in typeGroup)
                {
                    var jsonResult = new BenchmarkJsonResult
                    {
                        Type = result.BenchmarkInfo.Type.FullName,
                        Method = result.BenchmarkInfo.Method.Name,
                        DisplayName = result.DisplayName,
                        Success = result.IsSuccess,
                        IsBaseline = result.BenchmarkInfo.IsBaseline,
                        OperationsPerInvoke = result.BenchmarkInfo.OperationsPerInvoke
                    };

                    if (result.ParameterSet != null && result.ParameterSet.Values.Any())
                    {
                        jsonResult.Parameters = result.ParameterSet.Values;
                    }

                    if (result.IsSuccess)
                    {
                        jsonResult.Statistics = new StatisticsInfo
                        {
                            Mean = result.Statistics.Mean,
                            Median = result.Statistics.Median,
                            Min = result.Statistics.Min,
                            Max = result.Statistics.Max,
                            StdDev = result.Statistics.StdDev,
                            StdError = result.Statistics.StdError,
                            P95 = result.Statistics.P95,
                            P99 = result.Statistics.P99,
                            OpsPerSecond = result.Statistics.OpsPerSecond
                        };

                        if (result.MemoryStatistics != null)
                        {
                            jsonResult.Memory = new MemoryInfo
                            {
                                BytesAllocatedPerOperation = result.MemoryStatistics.BytesAllocatedPerOperation,
                                Gen0CollectionsPer1000 = result.MemoryStatistics.Gen0CollectionsPer1000,
                                Gen1CollectionsPer1000 = result.MemoryStatistics.Gen1CollectionsPer1000,
                                Gen2CollectionsPer1000 = result.MemoryStatistics.Gen2CollectionsPer1000
                            };
                        }

                        jsonResult.Measurements = result.Measurements.Select(m => new MeasurementInfo
                        {
                            Iteration = m.Iteration,
                            ElapsedNanoseconds = m.ElapsedNanoseconds,
                            Operations = m.Operations,
                            NanosecondsPerOperation = m.NanosecondsPerOperation
                        }).ToList();
                    }
                    else
                    {
                        jsonResult.Error = new ErrorInfo
                        {
                            Message = result.Error?.Message,
                            StackTrace = result.Error?.StackTrace,
                            Type = result.Error?.GetType().Name
                        };
                    }

                    report.Benchmarks.Add(jsonResult);
                }
            }

            // Calculate relative performance
            var baselineResults = report.Benchmarks.Where(b => b.IsBaseline).ToList();
            foreach (BenchmarkJsonResult? baseline in baselineResults)
            {
                var relatedBenchmarks = report.Benchmarks
                    .Where(b => b.Type == baseline.Type && !b.IsBaseline && b.Success)
                    .ToList();

                foreach (BenchmarkJsonResult? benchmark in relatedBenchmarks)
                {
                    if (baseline.Statistics != null && benchmark.Statistics != null)
                    {
                        benchmark.RatioToBaseline = benchmark.Statistics.Mean / baseline.Statistics.Mean;
                    }
                }
            }

            return report;
        }

        // JSON Model Classes
        private class BenchmarkJsonReport
        {
            public string Version { get; set; } = "";
            public string Generator { get; set; } = "";
            public DateTime Timestamp { get; set; }
            public double Duration { get; set; }
            public EnvironmentInfo Environment { get; set; } = new();
            public SummaryInfo Summary { get; set; } = new();
            public List<BenchmarkJsonResult> Benchmarks { get; set; } = [];
        }

        private class EnvironmentInfo
        {
            public string OS { get; set; } = "";
            public int ProcessorCount { get; set; }
            public string Runtime { get; set; } = "";
            public string MachineName { get; set; } = "";
            public string Architecture { get; set; } = "";
        }

        private class SummaryInfo
        {
            public int TotalBenchmarks { get; set; }
            public int SuccessfulBenchmarks { get; set; }
            public int FailedBenchmarks { get; set; }
            public double TotalDuration { get; set; }
        }

        private class BenchmarkJsonResult
        {
            public string Type { get; set; } = "";
            public string Method { get; set; } = "";
            public string DisplayName { get; set; } = "";
            public bool Success { get; set; }
            public bool IsBaseline { get; set; }
            public long OperationsPerInvoke { get; set; }
            public Dictionary<string, object?>? Parameters { get; set; }
            public StatisticsInfo? Statistics { get; set; }
            public MemoryInfo? Memory { get; set; }
            public List<MeasurementInfo>? Measurements { get; set; }
            public ErrorInfo? Error { get; set; }
            public double? RatioToBaseline { get; set; }
        }

        private class StatisticsInfo
        {
            public double Mean { get; set; }
            public double Median { get; set; }
            public double Min { get; set; }
            public double Max { get; set; }
            public double StdDev { get; set; }
            public double StdError { get; set; }
            public double P95 { get; set; }
            public double P99 { get; set; }
            public double OpsPerSecond { get; set; }
        }

        private class MemoryInfo
        {
            public long BytesAllocatedPerOperation { get; set; }
            public double Gen0CollectionsPer1000 { get; set; }
            public double Gen1CollectionsPer1000 { get; set; }
            public double Gen2CollectionsPer1000 { get; set; }
        }

        private class MeasurementInfo
        {
            public int Iteration { get; set; }
            public double ElapsedNanoseconds { get; set; }
            public long Operations { get; set; }
            public double NanosecondsPerOperation { get; set; }
        }

        private class ErrorInfo
        {
            public string? Message { get; set; }
            public string? StackTrace { get; set; }
            public string? Type { get; set; }
        }
    }
}
