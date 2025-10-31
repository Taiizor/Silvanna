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
            BaselineManager manager = new();
            BenchmarkSummary summary = CreateTestSummary();
            string baselineName = "test-baseline-" + Guid.NewGuid();

            // Act
            manager.SaveBaseline(baselineName, summary, "Test baseline");
            List<BaselineInfo> baselines = manager.ListBaselines().ToList();

            // Assert
            baselines.Should().Contain(b => b.Name == baselineName);

            // Cleanup
            manager.DeleteBaseline(baselineName);
        }

        [Fact]
        public void Should_Compare_With_Baseline()
        {
            // Arrange
            BaselineManager manager = new();
            string baselineName = "test-baseline-" + Guid.NewGuid();
            BenchmarkSummary baselineSummary = CreateTestSummaryWithMean(1000);
            BenchmarkSummary currentSummary = CreateTestSummaryWithMean(1200); // 20% slower

            // Act
            manager.SaveBaseline(baselineName, baselineSummary);
            BaselineComparison comparison = manager.CompareWithBaseline(baselineName, currentSummary);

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
            BaselineManager manager = new();
            string baselineName = "test-baseline-" + Guid.NewGuid();
            BenchmarkSummary baselineSummary = CreateTestSummaryWithMean(1000);
            BenchmarkSummary currentSummary = CreateTestSummaryWithMean(500); // 50% faster

            // Act
            manager.SaveBaseline(baselineName, baselineSummary);
            BaselineComparison comparison = manager.CompareWithBaseline(baselineName, currentSummary);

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
            BaselineManager manager = new();
            string baselineName = "test-baseline-" + Guid.NewGuid();
            BenchmarkSummary summary = CreateTestSummary();

            // Act
            manager.SaveBaseline(baselineName, summary);
            manager.DeleteBaseline(baselineName);
            IEnumerable<BaselineInfo> baselines = manager.ListBaselines();

            // Assert
            baselines.Should().NotContain(b => b.Name == baselineName);
        }

        private BenchmarkSummary CreateTestSummary()
        {
            return CreateTestSummaryWithMean(1000);
        }

        private BenchmarkSummary CreateTestSummaryWithMean(double meanTime)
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

            // Add measurements with the specified mean
            for (int i = 0; i < 10; i++)
            {
                result.Measurements.Add(new Measurement
                {
                    Iteration = i,
                    ElapsedNanoseconds = meanTime + ((i - 5) * 10), // Some variance around mean
                    Operations = 1
                });
            }

            // Calculate statistics from measurements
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
