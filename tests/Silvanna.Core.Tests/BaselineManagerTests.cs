using System;
using System.Linq;
using FluentAssertions;
using Silvanna.Core.Baseline;
using Silvanna.Core.Engine;
using Xunit;

namespace Silvanna.Core.Tests
{
    public class BaselineManagerTests
    {
        [Fact]
        public void Should_Save_And_Load_Baseline()
        {
            // Arrange
            var manager = new BaselineManager();
            var summary = CreateTestSummary();
            var baselineName = "test-baseline-" + Guid.NewGuid();

            // Act
            manager.SaveBaseline(baselineName, summary, "Test baseline");
            var baselines = manager.ListBaselines().ToList();

            // Assert
            baselines.Should().Contain(b => b.Name == baselineName);
            
            // Cleanup
            manager.DeleteBaseline(baselineName);
        }

        [Fact]
        public void Should_Compare_With_Baseline()
        {
            // Arrange
            var manager = new BaselineManager();
            var baselineName = "test-baseline-" + Guid.NewGuid();
            var baselineSummary = CreateTestSummary();
            var currentSummary = CreateTestSummary();
            
            // Make current results slower
            foreach (var result in currentSummary.Results)
            {
                result.Statistics.Mean *= 1.2; // 20% slower
            }

            // Act
            manager.SaveBaseline(baselineName, baselineSummary);
            var comparison = manager.CompareWithBaseline(baselineName, currentSummary);

            // Assert
            comparison.Should().NotBeNull();
            comparison.BaselineName.Should().Be(baselineName);
            comparison.Comparisons.Should().NotBeEmpty();
            comparison.AverageSpeedup.Should().BeLessThan(1.0); // Slower
            comparison.TotalRegressions.Should().BeGreaterThan(0);

            // Cleanup
            manager.DeleteBaseline(baselineName);
        }

        [Fact]
        public void Should_Detect_Improvements()
        {
            // Arrange
            var manager = new BaselineManager();
            var baselineName = "test-baseline-" + Guid.NewGuid();
            var baselineSummary = CreateTestSummary();
            var currentSummary = CreateTestSummary();
            
            // Make current results faster
            foreach (var result in currentSummary.Results)
            {
                result.Statistics.Mean *= 0.5; // 50% faster
            }

            // Act
            manager.SaveBaseline(baselineName, baselineSummary);
            var comparison = manager.CompareWithBaseline(baselineName, currentSummary);

            // Assert
            comparison.TotalImprovements.Should().BeGreaterThan(0);
            comparison.AverageSpeedup.Should().BeGreaterThan(1.5);

            // Cleanup
            manager.DeleteBaseline(baselineName);
        }

        [Fact]
        public void Should_Delete_Baseline()
        {
            // Arrange
            var manager = new BaselineManager();
            var baselineName = "test-baseline-" + Guid.NewGuid();
            var summary = CreateTestSummary();

            // Act
            manager.SaveBaseline(baselineName, summary);
            manager.DeleteBaseline(baselineName);
            var baselines = manager.ListBaselines();

            // Assert
            baselines.Should().NotContain(b => b.Name == baselineName);
        }

        private BenchmarkSummary CreateTestSummary()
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
                ),
                Statistics = new Statistics
                {
                    Mean = 1000,
                    Median = 950,
                    Min = 800,
                    Max = 1200,
                    StdDev = 100
                }
            };

            for (int i = 0; i < 10; i++)
            {
                result.Measurements.Add(new Measurement
                {
                    Iteration = i,
                    ElapsedNanoseconds = 900 + i * 20,
                    Operations = 1
                });
            }

            summary.Results.Add(result);
            return summary;
        }

        private class TestBenchmark
        {
            public void TestMethod() { }
        }
    }
}
