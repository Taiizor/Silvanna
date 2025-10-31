using System;
using System.Linq;
using System.Reflection;
using FluentAssertions;
using Silvanna;
using Silvanna.Attributes;
using Silvanna.Core.Engine;
using Xunit;

namespace Silvanna.Core.Tests
{
    public class BenchmarkDiscoveryTests
    {
        [Fact]
        public void Should_Discover_Benchmarks_With_SimpleBenchmark_Attribute()
        {
            // Arrange
            var runner = new BenchmarkRunner();
            var type = typeof(TestBenchmarkClass);
            
            // Act
            var benchmarks = DiscoverBenchmarks(runner, type);
            
            // Assert
            benchmarks.Should().NotBeEmpty();
            benchmarks.Should().HaveCount(2);
            benchmarks.All(b => b.Type == type).Should().BeTrue();
        }

        [Fact]
        public void Should_Identify_Baseline_Benchmark()
        {
            // Arrange
            var runner = new BenchmarkRunner();
            var type = typeof(TestBenchmarkClass);
            
            // Act
            var benchmarks = DiscoverBenchmarks(runner, type);
            var baseline = benchmarks.FirstOrDefault(b => b.IsBaseline);
            
            // Assert
            baseline.Should().NotBeNull();
            baseline!.Method.Name.Should().Be("BaselineMethod");
        }

        [Fact]
        public void Should_Discover_Setup_And_Cleanup_Methods()
        {
            // Arrange
            var runner = new BenchmarkRunner();
            var type = typeof(TestBenchmarkClass);
            
            // Act
            var benchmarks = DiscoverBenchmarks(runner, type);
            
            // Assert
            benchmarks.Should().AllSatisfy(benchmark =>
            {
                benchmark.SetupMethod.Should().NotBeNull();
                benchmark.SetupMethod!.Name.Should().Be("Setup");
                benchmark.CleanupMethod.Should().NotBeNull();
                benchmark.CleanupMethod!.Name.Should().Be("Cleanup");
            });
        }

        [Fact]
        public void Should_Skip_Benchmarks_With_Skip_Attribute()
        {
            // Arrange
            var runner = new BenchmarkRunner();
            var type = typeof(SkippedBenchmarkClass);
            
            // Act
            var benchmarks = DiscoverBenchmarks(runner, type);
            
            // Assert
            benchmarks.Should().BeEmpty();
        }

        [Fact]
        public void Should_Discover_Parameterized_Benchmarks()
        {
            // Arrange
            var runner = new BenchmarkRunner();
            var type = typeof(ParameterizedBenchmarkClass);
            
            // Act
            var benchmarks = DiscoverBenchmarks(runner, type);
            
            // Assert
            benchmarks.Should().HaveCount(1);
            var benchmark = benchmarks.First();
            benchmark.ParameterSets.Should().HaveCount(3); // 3 values in Params
            benchmark.ParameterSets.Select(p => p.Values["Size"]).Should().BeEquivalentTo(new[] { 10, 100, 1000 });
        }

        private List<BenchmarkInfo> DiscoverBenchmarks(BenchmarkRunner runner, Type type)
        {
            var method = typeof(BenchmarkRunner).GetMethod("DiscoverBenchmarks", 
                BindingFlags.NonPublic | BindingFlags.Instance);
            
            return (List<BenchmarkInfo>)method!.Invoke(runner, new[] { type })!;
        }

        [SimpleBenchmark]
        private class TestBenchmarkClass
        {
            [GlobalSetup]
            public void Setup() { }

            [GlobalCleanup]
            public void Cleanup() { }

            [Benchmark(Baseline = true)]
            public void BaselineMethod() { }

            [Benchmark]
            public void RegularMethod() { }
        }

        [SimpleBenchmark(Skip = true)]
        private class SkippedBenchmarkClass
        {
            [Benchmark]
            public void Method() { }
        }

        [SimpleBenchmark]
        private class ParameterizedBenchmarkClass
        {
            [Params(10, 100, 1000)]
            public int Size { get; set; }

            [Benchmark]
            public void Method() { }
        }
    }
}
