using FluentAssertions;
using Silvanna.Core.Analysis;
using Silvanna.Core.Engine;
using Xunit;

namespace Silvanna.Core.Tests
{
    public class RegressionDetectorTests
    {
        [Fact]
        public void Should_Detect_Performance_Regression()
        {
            // Arrange
            RegressionDetector detector = new();
            BenchmarkSummary baseline = CreateBenchmarkSummary(1000);
            BenchmarkSummary current = CreateBenchmarkSummary(1500); // 50% slower

            // Act
            RegressionAnalysis analysis = detector.AnalyzeResults(current, baseline);

            // Assert
            analysis.Should().NotBeNull();
            analysis.HasCriticalRegressions.Should().BeTrue();
            analysis.TotalRegressions.Should().BeGreaterThan(0);
            analysis.Regressions.Should().NotBeEmpty();
            analysis.Regressions.First().PercentChange.Should().BeApproximately(50, 5);
            analysis.Regressions.First().Severity.Should().Be(RegressionSeverity.Critical);
        }

        [Fact]
        public void Should_Detect_Performance_Improvement()
        {
            // Arrange
            RegressionDetector detector = new();
            BenchmarkSummary baseline = CreateBenchmarkSummary(2000);
            BenchmarkSummary current = CreateBenchmarkSummary(1000); // 50% faster

            // Act
            RegressionAnalysis analysis = detector.AnalyzeResults(current, baseline);

            // Assert
            analysis.TotalImprovements.Should().BeGreaterThan(0);
            analysis.Improvements.Should().NotBeEmpty();
            analysis.Improvements.First().PercentChange.Should().BeApproximately(-50, 5);
        }

        [Fact]
        public void Should_Not_Detect_Regression_Within_Threshold()
        {
            // Arrange
            RegressionDetector detector = new(new RegressionSettings { RegressionThreshold = 0.2 });
            BenchmarkSummary baseline = CreateBenchmarkSummary(1000);
            BenchmarkSummary current = CreateBenchmarkSummary(1050); // 5% slower, below 20% threshold

            // Act
            RegressionAnalysis analysis = detector.AnalyzeResults(current, baseline);

            // Assert
            analysis.TotalRegressions.Should().Be(0);
            analysis.HasCriticalRegressions.Should().BeFalse();
        }

        [Fact]
        public void Should_Classify_Regression_Severity()
        {
            // Arrange
            RegressionDetector detector = new();

            // Minor regression (15% slower)
            BenchmarkSummary minorBaseline = CreateBenchmarkSummary(1000);
            BenchmarkSummary minorCurrent = CreateBenchmarkSummary(1150);

            // Major regression (30% slower)
            BenchmarkSummary majorBaseline = CreateBenchmarkSummary(1000);
            BenchmarkSummary majorCurrent = CreateBenchmarkSummary(1300);

            // Critical regression (60% slower)
            BenchmarkSummary criticalBaseline = CreateBenchmarkSummary(1000);
            BenchmarkSummary criticalCurrent = CreateBenchmarkSummary(1600);

            // Act
            RegressionAnalysis minorAnalysis = detector.AnalyzeResults(minorCurrent, minorBaseline);
            RegressionAnalysis majorAnalysis = detector.AnalyzeResults(majorCurrent, majorBaseline);
            RegressionAnalysis criticalAnalysis = detector.AnalyzeResults(criticalCurrent, criticalBaseline);

            // Assert
            minorAnalysis.Regressions.First().Severity.Should().Be(RegressionSeverity.Minor);
            majorAnalysis.Regressions.First().Severity.Should().Be(RegressionSeverity.Major);
            criticalAnalysis.Regressions.First().Severity.Should().Be(RegressionSeverity.Critical);
        }

        [Fact]
        public void Should_Handle_No_Baseline_Gracefully()
        {
            // Arrange
            RegressionDetector detector = new();
            BenchmarkSummary current = CreateBenchmarkSummary(1000);

            // Act
            RegressionAnalysis analysis = detector.AnalyzeResults(current, null);

            // Assert
            analysis.Should().NotBeNull();
            analysis.Warnings.Should().Contain(w => w.Contains("baseline"));
            analysis.TotalRegressions.Should().Be(0);
        }

        private BenchmarkSummary CreateBenchmarkSummary(double meanTime)
        {
            BenchmarkSummary summary = new();

            BenchmarkResult result = new()
            {
                BenchmarkInfo = new BenchmarkInfo(
                    typeof(TestBenchmark),
                    typeof(TestBenchmark).GetMethod(nameof(TestBenchmark.TestMethod))!,
                    new Silvanna.Attributes.BenchmarkAttribute()
                )
                // IsSuccess is computed from Error == null, which is the default
            };

            // Add measurements with minimal variance for statistical significance
            Random random = new(42);
            for (int i = 0; i < 30; i++)  // More measurements for better significance
            {
                double variance = (random.NextDouble() - 0.5) * 0.02; // ±1% variance (much smaller)
                result.Measurements.Add(new Measurement
                {
                    Iteration = i,
                    ElapsedNanoseconds = meanTime * (1 + variance),
                    Operations = 1
                });
            }

            result.Statistics = Statistics.Calculate(result.Measurements);
            summary.Results.Add(result);
            return summary;
        }

        private class TestBenchmark
        {
            public void TestMethod() { }
        }
    }
}
