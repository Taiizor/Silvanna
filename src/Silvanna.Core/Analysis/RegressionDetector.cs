using Silvanna.Core.Engine;

namespace Silvanna.Core.Analysis
{
    /// <summary>
    /// Detects performance regressions by analyzing benchmark results over time.
    /// </summary>
    public class RegressionDetector
    {
        private readonly RegressionSettings _settings;
        private readonly List<RegressionHistory> _history;

        /// <summary>
        /// Initializes a new instance of the <see cref="RegressionDetector"/> class.
        /// </summary>
        public RegressionDetector(RegressionSettings? settings = null)
        {
            _settings = settings ?? RegressionSettings.Default;
            _history = [];
        }

        /// <summary>
        /// Analyzes benchmark results for regressions.
        /// </summary>
        public RegressionAnalysis AnalyzeResults(BenchmarkSummary current, BenchmarkSummary? previous = null)
        {
            RegressionAnalysis analysis = new()
            {
                Timestamp = DateTime.UtcNow,
                Settings = _settings,
                Regressions = [],
                Improvements = [],
                Warnings = []
            };

            if (previous == null && _history.Count == 0)
            {
                // No baseline to compare against
                analysis.Warnings.Add("No baseline available for regression detection");
                SaveToHistory(current);
                return analysis;
            }

            BenchmarkSummary? baseline = previous ?? GetHistoricalBaseline();
            if (baseline == null)
            {
                analysis.Warnings.Add("Could not establish baseline for comparison");
                SaveToHistory(current);
                return analysis;
            }

            foreach (BenchmarkResult? currentResult in current.Results.Where(r => r.IsSuccess))
            {
                BenchmarkResult? baselineResult = FindMatchingResult(baseline, currentResult);
                if (baselineResult == null)
                {
                    continue;
                }

                RegressionInfo? regressionInfo = AnalyzeSingleBenchmark(currentResult, baselineResult);

                if (regressionInfo != null)
                {
                    if (regressionInfo.IsRegression)
                    {
                        analysis.Regressions.Add(regressionInfo);
                    }
                    else if (regressionInfo.IsImprovement)
                    {
                        analysis.Improvements.Add(new ImprovementInfo(regressionInfo));
                    }
                }
            }

            // Trend analysis if we have enough history
            if (_history.Count >= _settings.MinHistoryForTrend)
            {
                PerformTrendAnalysis(analysis, current);
            }

            // Overall assessment
            analysis.HasCriticalRegressions = analysis.Regressions.Any(r => r.Severity == RegressionSeverity.Critical);
            analysis.TotalRegressions = analysis.Regressions.Count;
            analysis.TotalImprovements = analysis.Improvements.Count;

            SaveToHistory(current);
            return analysis;
        }

        private RegressionInfo? AnalyzeSingleBenchmark(BenchmarkResult current, BenchmarkResult baseline)
        {
            var baselineMean = baseline.Statistics.Mean;
            var currentMean = current.Statistics.Mean;
            var baselineStdDev = baseline.Statistics.StdDev;
            var currentStdDev = current.Statistics.StdDev;

            // Calculate relative change
            var relativeChange = (currentMean - baselineMean) / baselineMean;
            var percentChange = relativeChange * 100;

            // Statistical significance test (Welch's t-test)
            StatisticalSignificance significance = CalculateStatisticalSignificance(
                baselineMean, baselineStdDev, baseline.Measurements.Count,
                currentMean, currentStdDev, current.Measurements.Count);

            // Check if change is significant
            if (!significance.IsSignificant)
            {
                return null;
            }

            // Determine if it's a regression or improvement
            var isRegression = relativeChange > _settings.RegressionThreshold;
            var isImprovement = relativeChange < -_settings.ImprovementThreshold;

            if (!isRegression && !isImprovement)
            {
                return null;
            }

            RegressionInfo info = new()
            {
                BenchmarkName = current.DisplayName,
                BaselineMean = baselineMean,
                CurrentMean = currentMean,
                RelativeChange = relativeChange,
                PercentChange = percentChange,
                PValue = significance.PValue,
                ConfidenceLevel = significance.ConfidenceLevel,
                IsRegression = isRegression,
                IsImprovement = isImprovement
            };

            if (isRegression)
            {
                // Determine severity
                if (relativeChange > _settings.CriticalRegressionThreshold)
                {
                    info.Severity = RegressionSeverity.Critical;
                }
                else if (relativeChange > _settings.MajorRegressionThreshold)
                {
                    info.Severity = RegressionSeverity.Major;
                }
                else
                {
                    info.Severity = RegressionSeverity.Minor;
                }

                // Check memory regression
                if (current.MemoryStatistics != null && baseline.MemoryStatistics != null)
                {
                    var memoryChange = (double)(current.MemoryStatistics.BytesAllocatedPerOperation -
                                               baseline.MemoryStatistics.BytesAllocatedPerOperation) /
                                               Math.Max(1, baseline.MemoryStatistics.BytesAllocatedPerOperation);

                    if (memoryChange > _settings.MemoryRegressionThreshold)
                    {
                        info.HasMemoryRegression = true;
                        info.MemoryChangePercent = memoryChange * 100;
                    }
                }
            }

            return info;
        }

        private void PerformTrendAnalysis(RegressionAnalysis analysis, BenchmarkSummary current)
        {
            foreach (BenchmarkResult? result in current.Results.Where(r => r.IsSuccess))
            {
                List<(DateTime, double)> historicalData = GetHistoricalData(result.DisplayName);
                if (historicalData.Count < 3)
                {
                    continue;
                }

                // Add current data point
                historicalData.Add((DateTime.UtcNow, result.Statistics.Mean));

                // Perform linear regression to detect trends
                TrendInfo trend = CalculateTrend(historicalData);

                if (trend.IsSignificant)
                {
                    if (trend.Slope > 0 && trend.RSquared > 0.7)
                    {
                        analysis.Warnings.Add($"⚠️ Upward trend detected in {result.DisplayName}: " +
                            $"{trend.SlopePercent:F1}% increase per run (R²={trend.RSquared:F2})");
                    }
                    else if (trend.Slope < 0 && trend.RSquared > 0.7)
                    {
                        analysis.Warnings.Add($"✅ Downward trend detected in {result.DisplayName}: " +
                            $"{Math.Abs(trend.SlopePercent):F1}% improvement per run (R²={trend.RSquared:F2})");
                    }
                }
            }
        }

        private TrendInfo CalculateTrend(List<(DateTime Time, double Value)> data)
        {
            var n = data.Count;
            if (n < 3)
            {
                return new TrendInfo { IsSignificant = false };
            }

            // Convert times to numeric values (hours since first measurement)
            DateTime firstTime = data[0].Time;
            var x = data.Select(d => (d.Time - firstTime).TotalHours).ToArray();
            var y = data.Select(d => d.Value).ToArray();

            // Calculate linear regression
            var xMean = x.Average();
            var yMean = y.Average();

            var ssXX = x.Sum(xi => Math.Pow(xi - xMean, 2));
            var ssYY = y.Sum(yi => Math.Pow(yi - yMean, 2));
            var ssXY = x.Zip(y, (xi, yi) => (xi - xMean) * (yi - yMean)).Sum();

            var slope = ssXY / ssXX;
            var intercept = yMean - (slope * xMean);
            var rSquared = Math.Pow(ssXY, 2) / (ssXX * ssYY);

            // Calculate slope as percentage change
            var slopePercent = slope / yMean * 100;

            // Test for significance
            var standardError = Math.Sqrt((1 - rSquared) * ssYY / (n - 2)) / Math.Sqrt(ssXX);
            var tStatistic = Math.Abs(slope / standardError);
            var isSignificant = tStatistic > 2.0; // Approximate for 95% confidence

            return new TrendInfo
            {
                Slope = slope,
                Intercept = intercept,
                RSquared = rSquared,
                SlopePercent = slopePercent,
                IsSignificant = isSignificant
            };
        }

        private StatisticalSignificance CalculateStatisticalSignificance(
            double mean1, double stdDev1, int n1,
            double mean2, double stdDev2, int n2)
        {
            // Welch's t-test for unequal variances
            var variance1 = Math.Pow(stdDev1, 2);
            var variance2 = Math.Pow(stdDev2, 2);

            var standardError = Math.Sqrt((variance1 / n1) + (variance2 / n2));
            if (standardError == 0)
            {
                return new StatisticalSignificance { IsSignificant = false };
            }

            var tStatistic = Math.Abs(mean1 - mean2) / standardError;

            // Calculate degrees of freedom (Welch-Satterthwaite equation)
            var df = Math.Pow((variance1 / n1) + (variance2 / n2), 2) /
                    ((Math.Pow(variance1 / n1, 2) / (n1 - 1)) + (Math.Pow(variance2 / n2, 2) / (n2 - 1)));

            // Approximate p-value (simplified)
            var pValue = CalculateApproximatePValue(tStatistic, df);
            var confidenceLevel = 1 - pValue;

            return new StatisticalSignificance
            {
                TStatistic = tStatistic,
                DegreesOfFreedom = df,
                PValue = pValue,
                ConfidenceLevel = confidenceLevel,
                IsSignificant = pValue < _settings.SignificanceLevel
            };
        }

        private double CalculateApproximatePValue(double tStatistic, double df)
        {
            // Simplified p-value calculation
            // In production, use proper t-distribution CDF
            if (df < 1)
            {
                return 1.0;
            }

            Dictionary<int, double> criticalValues = new()
            {
                { 1, 12.706 }, { 5, 2.571 }, { 10, 2.228 },
                { 20, 2.086 }, { 30, 2.042 }, { 50, 2.009 },
                { 100, 1.984 }, { int.MaxValue, 1.96 }
            };

            var closestDf = criticalValues.Keys.OrderBy(k => Math.Abs(k - df)).First();
            var criticalValue = criticalValues[closestDf];

            if (tStatistic > criticalValue * 2)
            {
                return 0.001; // p < 0.001
            }

            if (tStatistic > criticalValue)
            {
                return 0.05;      // p < 0.05
            }

            if (tStatistic > criticalValue * 0.5)
            {
                return 0.1; // p < 0.1
            }

            return 0.5; // Not significant
        }

        private BenchmarkResult? FindMatchingResult(BenchmarkSummary summary, BenchmarkResult target)
        {
            return summary.Results.FirstOrDefault(r =>
                r.IsSuccess && r.DisplayName == target.DisplayName);
        }

        private BenchmarkSummary? GetHistoricalBaseline()
        {
            return _history.OrderByDescending(h => h.Timestamp).FirstOrDefault()?.Summary;
        }

        private List<(DateTime, double)> GetHistoricalData(string benchmarkName)
        {
            return _history
                .Select(h => new
                {
                    Time = h.Timestamp,
                    Result = h.Summary.Results.FirstOrDefault(r => r.DisplayName == benchmarkName)
                })
                .Where(x => x.Result != null)
                .Select(x => (x.Time, x.Result!.Statistics.Mean))
                .ToList();
        }

        private void SaveToHistory(BenchmarkSummary summary)
        {
            _history.Add(new RegressionHistory
            {
                Timestamp = DateTime.UtcNow,
                Summary = summary
            });

            // Keep only recent history
            while (_history.Count > _settings.MaxHistorySize)
            {
                _history.RemoveAt(0);
            }
        }

        private class RegressionHistory
        {
            public DateTime Timestamp { get; set; }
            public BenchmarkSummary Summary { get; set; } = null!;
        }

        private class StatisticalSignificance
        {
            public double TStatistic { get; set; }
            public double DegreesOfFreedom { get; set; }
            public double PValue { get; set; }
            public double ConfidenceLevel { get; set; }
            public bool IsSignificant { get; set; }
        }

        private class TrendInfo
        {
            public double Slope { get; set; }
            public double Intercept { get; set; }
            public double RSquared { get; set; }
            public double SlopePercent { get; set; }
            public bool IsSignificant { get; set; }
        }
    }

    public class RegressionSettings
    {
        public double RegressionThreshold { get; set; } = 0.1; // 10% slower
        public double ImprovementThreshold { get; set; } = 0.1; // 10% faster
        public double CriticalRegressionThreshold { get; set; } = 0.5; // 50% slower
        public double MajorRegressionThreshold { get; set; } = 0.25; // 25% slower
        public double MemoryRegressionThreshold { get; set; } = 0.2; // 20% more memory
        public double SignificanceLevel { get; set; } = 0.05; // 95% confidence
        public int MinHistoryForTrend { get; set; } = 5;
        public int MaxHistorySize { get; set; } = 20;

        public static RegressionSettings Default => new();

        public static RegressionSettings Strict => new()
        {
            RegressionThreshold = 0.05,
            ImprovementThreshold = 0.05,
            CriticalRegressionThreshold = 0.2,
            MajorRegressionThreshold = 0.1
        };

        public static RegressionSettings Relaxed => new()
        {
            RegressionThreshold = 0.2,
            ImprovementThreshold = 0.2,
            CriticalRegressionThreshold = 1.0,
            MajorRegressionThreshold = 0.5
        };
    }

    public class RegressionAnalysis
    {
        public DateTime Timestamp { get; set; }
        public RegressionSettings Settings { get; set; } = null!;
        public List<RegressionInfo> Regressions { get; set; } = [];
        public List<ImprovementInfo> Improvements { get; set; } = [];
        public List<string> Warnings { get; set; } = [];
        public bool HasCriticalRegressions { get; set; }
        public int TotalRegressions { get; set; }
        public int TotalImprovements { get; set; }
    }

    public class RegressionInfo
    {
        public string BenchmarkName { get; set; } = "";
        public double BaselineMean { get; set; }
        public double CurrentMean { get; set; }
        public double RelativeChange { get; set; }
        public double PercentChange { get; set; }
        public double PValue { get; set; }
        public double ConfidenceLevel { get; set; }
        public bool IsRegression { get; set; }
        public bool IsImprovement { get; set; }
        public RegressionSeverity Severity { get; set; } = RegressionSeverity.None;
        public bool HasMemoryRegression { get; set; }
        public double MemoryChangePercent { get; set; }
    }

    public class ImprovementInfo : RegressionInfo
    {
        public ImprovementInfo() { }
        public ImprovementInfo(RegressionInfo info)
        {
            BenchmarkName = info.BenchmarkName;
            BaselineMean = info.BaselineMean;
            CurrentMean = info.CurrentMean;
            RelativeChange = info.RelativeChange;
            PercentChange = info.PercentChange;
            PValue = info.PValue;
            ConfidenceLevel = info.ConfidenceLevel;
            IsImprovement = true;
        }
    }

    public enum RegressionSeverity
    {
        None,
        Minor,
        Major,
        Critical
    }
}
