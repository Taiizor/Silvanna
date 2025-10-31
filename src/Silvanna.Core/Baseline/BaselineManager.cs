using Silvanna.Core.Engine;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Silvanna.Core.Baseline
{
    /// <summary>
    /// Manages performance baselines for comparing benchmark results over time.
    /// </summary>
    public class BaselineManager
    {
        private readonly string _baselineDirectory;
        private readonly Dictionary<string, BaselineData> _baselines;

        /// <summary>
        /// Initializes a new instance of the <see cref="BaselineManager"/> class.
        /// </summary>
        /// <param name="baselineDirectory">Directory to store baseline files.</param>
        public BaselineManager(string? baselineDirectory = null)
        {
            _baselineDirectory = baselineDirectory ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Silvanna",
                "Baselines");

            Directory.CreateDirectory(_baselineDirectory);
            _baselines = [];
            LoadBaselines();
        }

        /// <summary>
        /// Saves current benchmark results as a baseline.
        /// </summary>
        public void SaveBaseline(string name, BenchmarkSummary summary, string? description = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Baseline name cannot be empty.", nameof(name));
            }

            BaselineData baseline = new()
            {
                Name = name,
                Description = description ?? $"Baseline created at {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}",
                CreatedAt = DateTime.UtcNow,
                Environment = new BaselineEnvironment
                {
                    OS = summary.Environment.OS,
                    ProcessorCount = summary.Environment.ProcessorCount,
                    Runtime = summary.Environment.Runtime,
                    MachineName = summary.Environment.MachineName
                },
                Results = []
            };

            foreach (BenchmarkResult? result in summary.Results.Where(r => r.IsSuccess))
            {
                baseline.Results.Add(new BaselineResult
                {
                    BenchmarkName = result.DisplayName,
                    TypeName = result.BenchmarkInfo.Type.FullName ?? result.BenchmarkInfo.Type.Name,
                    MethodName = result.BenchmarkInfo.Method.Name,
                    Parameters = result.ParameterSet?.Values ?? [],
                    Mean = result.Statistics.Mean,
                    Median = result.Statistics.Median,
                    StdDev = result.Statistics.StdDev,
                    Min = result.Statistics.Min,
                    Max = result.Statistics.Max,
                    MemoryAllocated = result.MemoryStatistics?.BytesAllocatedPerOperation ?? 0
                });
            }

            _baselines[name] = baseline;
            SaveToFile(baseline);

            Console.WriteLine($"✅ Baseline '{name}' saved with {baseline.Results.Count} benchmarks");
        }

        /// <summary>
        /// Compares current results against a baseline.
        /// </summary>
        public BaselineComparison CompareWithBaseline(string baselineName, BenchmarkSummary currentResults)
        {
            if (!_baselines.TryGetValue(baselineName, out BaselineData? baseline))
            {
                throw new ArgumentException($"Baseline '{baselineName}' not found.", nameof(baselineName));
            }

            BaselineComparison comparison = new()
            {
                BaselineName = baselineName,
                BaselineDate = baseline.CreatedAt,
                CurrentDate = DateTime.UtcNow,
                Comparisons = []
            };

            foreach (BenchmarkResult? currentResult in currentResults.Results.Where(r => r.IsSuccess))
            {
                BaselineResult baselineResult = baseline.Results.FirstOrDefault(b =>
                    b.BenchmarkName == currentResult.DisplayName ||
                    (b.TypeName == (currentResult.BenchmarkInfo.Type.FullName ?? currentResult.BenchmarkInfo.Type.Name) &&
                     b.MethodName == currentResult.BenchmarkInfo.Method.Name));

                if (baselineResult != null)
                {
                    var speedup = baselineResult.Mean / currentResult.Statistics.Mean;
                    var percentChange = (currentResult.Statistics.Mean - baselineResult.Mean) / baselineResult.Mean * 100;
                    var isRegression = false;
                    var threshold = 0.1; // 10% threshold

                    // Statistical significance check using t-test approximation
                    var pooledStdDev = Math.Sqrt(
                        (Math.Pow(baselineResult.StdDev, 2) + Math.Pow(currentResult.Statistics.StdDev, 2)) / 2);

                    var tScore = Math.Abs(currentResult.Statistics.Mean - baselineResult.Mean) /
                                (pooledStdDev * Math.Sqrt(2.0 / _baselines.Count));

                    var isSignificant = tScore > 2.0; // Approximately 95% confidence

                    if (isSignificant && speedup < (1 - threshold))
                    {
                        isRegression = true;
                    }

                    comparison.Comparisons.Add(new BenchmarkComparison
                    {
                        BenchmarkName = currentResult.DisplayName,
                        BaselineMean = baselineResult.Mean,
                        CurrentMean = currentResult.Statistics.Mean,
                        Speedup = speedup,
                        PercentChange = percentChange,
                        IsRegression = isRegression,
                        IsImprovement = speedup > (1 + threshold) && isSignificant,
                        IsStatisticallySignificant = isSignificant,
                        BaselineMemory = baselineResult.MemoryAllocated,
                        CurrentMemory = currentResult.MemoryStatistics?.BytesAllocatedPerOperation ?? 0
                    });
                }
            }

            comparison.TotalRegressions = comparison.Comparisons.Count(c => c.IsRegression);
            comparison.TotalImprovements = comparison.Comparisons.Count(c => c.IsImprovement);
            comparison.AverageSpeedup = comparison.Comparisons.Any()
                ? comparison.Comparisons.Average(c => c.Speedup)
                : 1.0;

            return comparison;
        }

        /// <summary>
        /// Lists all available baselines.
        /// </summary>
        public IEnumerable<BaselineInfo> ListBaselines()
        {
            return _baselines.Values.Select(b => new BaselineInfo
            {
                Name = b.Name,
                Description = b.Description,
                CreatedAt = b.CreatedAt,
                BenchmarkCount = b.Results.Count
            });
        }

        /// <summary>
        /// Deletes a baseline.
        /// </summary>
        public void DeleteBaseline(string name)
        {
            if (_baselines.Remove(name))
            {
                var filePath = GetBaselineFilePath(name);
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
                Console.WriteLine($"✅ Baseline '{name}' deleted");
            }
        }

        /// <summary>
        /// Exports baseline comparison to HTML report.
        /// </summary>
        public void ExportComparisonReport(BaselineComparison comparison, string outputPath)
        {
            var html = GenerateComparisonHtml(comparison);
            File.WriteAllText(outputPath, html);
            Console.WriteLine($"📊 Comparison report saved to: {outputPath}");
        }

        private void LoadBaselines()
        {
            if (!Directory.Exists(_baselineDirectory))
            {
                return;
            }

            var files = Directory.GetFiles(_baselineDirectory, "*.baseline.json");
            foreach (var file in files)
            {
                try
                {
                    var json = File.ReadAllText(file);
                    BaselineData? baseline = JsonSerializer.Deserialize<BaselineData>(json);
                    if (baseline != null && !string.IsNullOrEmpty(baseline.Name))
                    {
                        _baselines[baseline.Name] = baseline;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ Failed to load baseline from {file}: {ex.Message}");
                }
            }
        }

        private void SaveToFile(BaselineData baseline)
        {
            var filePath = GetBaselineFilePath(baseline.Name);
            var json = JsonSerializer.Serialize(baseline, new JsonSerializerOptions
            {
                WriteIndented = true,
                Converters = { new JsonStringEnumConverter() }
            });
            File.WriteAllText(filePath, json);
        }

        private string GetBaselineFilePath(string name)
        {
            var safeFileName = string.Concat(name.Split(Path.GetInvalidFileNameChars()));
            return Path.Combine(_baselineDirectory, $"{safeFileName}.baseline.json");
        }

        private string GenerateComparisonHtml(BaselineComparison comparison)
        {
            StringBuilder sb = new();

            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html><head>");
            sb.AppendLine("<title>Silvanna Baseline Comparison</title>");
            sb.AppendLine("<style>");
            sb.AppendLine(@"
                body { font-family: Arial, sans-serif; margin: 20px; background: #f5f5f5; }
                h1 { color: #333; }
                .summary { background: white; padding: 20px; border-radius: 8px; margin-bottom: 20px; }
                .metric { display: inline-block; margin: 10px 20px; }
                .metric .value { font-size: 24px; font-weight: bold; }
                .improvement { color: #28a745; }
                .regression { color: #dc3545; }
                .neutral { color: #6c757d; }
                table { width: 100%; background: white; border-collapse: collapse; border-radius: 8px; overflow: hidden; }
                th { background: #007bff; color: white; padding: 12px; text-align: left; }
                td { padding: 10px; border-bottom: 1px solid #dee2e6; }
                tr:hover { background: #f8f9fa; }
                .badge { padding: 4px 8px; border-radius: 4px; font-size: 12px; }
                .badge-improvement { background: #d4edda; color: #155724; }
                .badge-regression { background: #f8d7da; color: #721c24; }
            </style>");
            sb.AppendLine("</head><body>");

            sb.AppendLine($"<h1>Performance Baseline Comparison</h1>");
            sb.AppendLine($"<div class='summary'>");
            sb.AppendLine($"<h2>Summary</h2>");
            sb.AppendLine($"<div class='metric'><div class='value {GetColorClass(comparison.AverageSpeedup)}'>{comparison.AverageSpeedup:F2}x</div><div>Average Speedup</div></div>");
            sb.AppendLine($"<div class='metric'><div class='value improvement'>{comparison.TotalImprovements}</div><div>Improvements</div></div>");
            sb.AppendLine($"<div class='metric'><div class='value regression'>{comparison.TotalRegressions}</div><div>Regressions</div></div>");
            sb.AppendLine($"<div class='metric'><div>Baseline: {comparison.BaselineName} ({comparison.BaselineDate:yyyy-MM-dd})</div></div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<table>");
            sb.AppendLine("<thead><tr>");
            sb.AppendLine("<th>Benchmark</th>");
            sb.AppendLine("<th>Baseline</th>");
            sb.AppendLine("<th>Current</th>");
            sb.AppendLine("<th>Speedup</th>");
            sb.AppendLine("<th>Change</th>");
            sb.AppendLine("<th>Status</th>");
            sb.AppendLine("</tr></thead>");
            sb.AppendLine("<tbody>");

            foreach (BenchmarkComparison? comp in comparison.Comparisons.OrderBy(c => c.Speedup))
            {
                sb.AppendLine("<tr>");
                sb.AppendLine($"<td>{comp.BenchmarkName}</td>");
                sb.AppendLine($"<td>{FormatTime(comp.BaselineMean)}</td>");
                sb.AppendLine($"<td>{FormatTime(comp.CurrentMean)}</td>");
                sb.AppendLine($"<td class='{GetColorClass(comp.Speedup)}'>{comp.Speedup:F2}x</td>");
                sb.AppendLine($"<td class='{GetColorClass(comp.Speedup)}'>{comp.PercentChange:+0.0;-0.0;0}%</td>");
                sb.AppendLine($"<td>{GetStatusBadge(comp)}</td>");
                sb.AppendLine("</tr>");
            }

            sb.AppendLine("</tbody></table>");
            sb.AppendLine("</body></html>");

            return sb.ToString();
        }

        private string GetColorClass(double speedup)
        {
            if (speedup > 1.1)
            {
                return "improvement";
            }

            if (speedup < 0.9)
            {
                return "regression";
            }

            return "neutral";
        }

        private string GetStatusBadge(BenchmarkComparison comp)
        {
            if (comp.IsRegression)
            {
                return "<span class='badge badge-regression'>⚠️ REGRESSION</span>";
            }

            if (comp.IsImprovement)
            {
                return "<span class='badge badge-improvement'>✅ IMPROVED</span>";
            }

            if (comp.IsStatisticallySignificant)
            {
                return "<span class='badge'>Changed</span>";
            }

            return "";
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
    }

    public class BaselineData
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public BaselineEnvironment Environment { get; set; } = new();
        public List<BaselineResult> Results { get; set; } = [];
    }

    public class BaselineEnvironment
    {
        public string OS { get; set; } = "";
        public int ProcessorCount { get; set; }
        public string Runtime { get; set; } = "";
        public string MachineName { get; set; } = "";
    }

    public class BaselineResult
    {
        public string BenchmarkName { get; set; } = "";
        public string TypeName { get; set; } = "";
        public string MethodName { get; set; } = "";
        public Dictionary<string, object?> Parameters { get; set; } = [];
        public double Mean { get; set; }
        public double Median { get; set; }
        public double StdDev { get; set; }
        public double Min { get; set; }
        public double Max { get; set; }
        public long MemoryAllocated { get; set; }
    }

    public class BaselineInfo
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public int BenchmarkCount { get; set; }
    }

    public class BaselineComparison
    {
        public string BaselineName { get; set; } = "";
        public DateTime BaselineDate { get; set; }
        public DateTime CurrentDate { get; set; }
        public List<BenchmarkComparison> Comparisons { get; set; } = [];
        public int TotalRegressions { get; set; }
        public int TotalImprovements { get; set; }
        public double AverageSpeedup { get; set; }
    }

    public class BenchmarkComparison
    {
        public string BenchmarkName { get; set; } = "";
        public double BaselineMean { get; set; }
        public double CurrentMean { get; set; }
        public double Speedup { get; set; }
        public double PercentChange { get; set; }
        public bool IsRegression { get; set; }
        public bool IsImprovement { get; set; }
        public bool IsStatisticallySignificant { get; set; }
        public long BaselineMemory { get; set; }
        public long CurrentMemory { get; set; }
    }
}
