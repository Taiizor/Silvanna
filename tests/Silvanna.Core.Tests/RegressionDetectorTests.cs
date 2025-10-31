using System;
using System.Linq;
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
            var detector = new RegressionDetector();
            var baseline = CreateBenchmarkSummary(1000);
            var current = CreateBenchmarkSummary(1500); // 50% slower

            // Act
            var analysis = detector.AnalyzeResults(current, baseline);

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
            var detector = new RegressionDetector();
            var baseline = CreateBenchmarkSummary(2000);
            var current = CreateBenchmarkSummary(1000); // 50% faster

            // Act
            var analysis = detector.AnalyzeResults(current, baseline);

            // Assert
            analysis.TotalImprovements.Should().BeGreaterThan(0);
            analysis.Improvements.Should().NotBeEmpty();
            analysis.Improvements.First().PercentChange.Should().BeApproximately(-50, 5);
        }

        [Fact]
        public void Should_Not_Detect_Regression_Within_Threshold()
        {
            // Arrange
            var detector = new RegressionDetector(new RegressionSettings { RegressionThreshold = 0.2 });
            var baseline = CreateBenchmarkSummary(1000);
            var current = CreateBenchmarkSummary(1050); // 5% slower, below 20% threshold

            // Act
            var analysis = detector.AnalyzeResults(current, baseline);

            // Assert
            analysis.TotalRegressions.Should().Be(0);
            analysis.HasCriticalRegressions.Should().BeFalse();
        }

        [Fact]
        public void Should_Classify_Regression_Severity()
        {
            // Arrange
            var detector = new RegressionDetector();
            
            // Minor regression (15% slower)
            var minorBaseline = CreateBenchmarkSummary(1000);
            var minorCurrent = CreateBenchmarkSummary(1150);
            
            // Major regression (30% slower)
            var majorBaseline = CreateBenchmarkSummary(1000);
            var majorCurrent = CreateBenchmarkSummary(1300);
            
            // Critical regression (60% slower)
            var criticalBaseline = CreateBenchmarkSummary(1000);
            var criticalCurrent = CreateBenchmarkSummary(1600);

            // Act
            var minorAnalysis = detector.AnalyzeResults(minorCurrent, minorBaseline);
            var majorAnalysis = detector.AnalyzeResults(majorCurrent, majorBaseline);
            var criticalAnalysis = detector.AnalyzeResults(criticalCurrent, criticalBaseline);

            // Assert
            minorAnalysis.Regressions.First().Severity.Should().Be(RegressionSeverity.Minor);
            majorAnalysis.Regressions.First().Severity.Should().Be(RegressionSeverity.Major);
            criticalAnalysis.Regressions.First().Severity.Should().Be(RegressionSeverity.Critical);
        }

        [Fact]
        public void Should_Handle_No_Baseline_Gracefully()
        {
            // Arrange
            var detector = new RegressionDetector();
            var current = CreateBenchmarkSummary(1000);

            // Act
            var analysis = detector.AnalyzeResults(current, null);

            // Assert
            analysis.Should().NotBeNull();
            analysis.Warnings.Should().Contain(w => w.Contains("baseline"));
            analysis.TotalRegressions.Should().Be(0);
        }

        private BenchmarkSummary CreateBenchmarkSummary(double meanTime)
        {
            var summary = new BenchmarkSummary
            {
                Environment = new EnvironmentInfo()
            };

            var result = new BenchmarkResult
            {
                BenchmarkInfo = new BenchmarkInfo(
                    typeof(TestBenchmark),
                    typeof(TestBenchmark).GetMethod(nameof(TestBenchmark.TestMethod))!,
                    new Silvanna.Attributes.BenchmarkAttribute()
                )
            };

            // Add measurements with some variance
            var random = new Random(42);
            for (int i = 0; i < 20; i++)
            {
                var variance = (random.NextDouble() - 0.5) * 0.2; // ±10% variance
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
