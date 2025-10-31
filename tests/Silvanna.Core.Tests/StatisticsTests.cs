using System;
using System.Collections.Generic;
using FluentAssertions;
using Silvanna.Core.Engine;
using Xunit;

namespace Silvanna.Core.Tests
{
    public class StatisticsTests
    {
        [Fact]
        public void Should_Calculate_Mean_Correctly()
        {
            // Arrange
            var measurements = CreateMeasurements(new[] { 100.0, 200.0, 300.0, 400.0, 500.0 });
            
            // Act
            var stats = Statistics.Calculate(measurements);
            
            // Assert
            stats.Mean.Should().BeApproximately(300.0, 0.01);
        }

        [Fact]
        public void Should_Calculate_Median_For_Odd_Count()
        {
            // Arrange
            var measurements = CreateMeasurements(new[] { 100.0, 200.0, 300.0, 400.0, 500.0 });
            
            // Act
            var stats = Statistics.Calculate(measurements);
            
            // Assert
            stats.Median.Should().BeApproximately(300.0, 0.01);
        }

        [Fact]
        public void Should_Calculate_Median_For_Even_Count()
        {
            // Arrange
            var measurements = CreateMeasurements(new[] { 100.0, 200.0, 300.0, 400.0 });
            
            // Act
            var stats = Statistics.Calculate(measurements);
            
            // Assert
            stats.Median.Should().BeApproximately(250.0, 0.01);
        }

        [Fact]
        public void Should_Calculate_Min_Max_Correctly()
        {
            // Arrange
            var measurements = CreateMeasurements(new[] { 50.0, 150.0, 250.0, 350.0, 450.0 });
            
            // Act
            var stats = Statistics.Calculate(measurements);
            
            // Assert
            stats.Min.Should().BeApproximately(50.0, 0.01);
            stats.Max.Should().BeApproximately(450.0, 0.01);
        }

        [Fact]
        public void Should_Calculate_Standard_Deviation()
        {
            // Arrange
            var measurements = CreateMeasurements(new[] { 2.0, 4.0, 4.0, 4.0, 5.0, 5.0, 7.0, 9.0 });
            
            // Act
            var stats = Statistics.Calculate(measurements);
            
            // Assert
            stats.Mean.Should().BeApproximately(5.0, 0.01);
            stats.StdDev.Should().BeApproximately(2.0, 0.01);
        }

        [Fact]
        public void Should_Calculate_Operations_Per_Second()
        {
            // Arrange
            var measurements = CreateMeasurements(new[] { 1_000_000.0 }); // 1ms in nanoseconds
            
            // Act
            var stats = Statistics.Calculate(measurements);
            
            // Assert
            stats.OpsPerSecond.Should().BeApproximately(1_000_000, 0.01); // 1000 ops/sec for 1ms per op
        }

        [Fact]
        public void Should_Calculate_Percentiles()
        {
            // Arrange
            var values = new double[100];
            for (int i = 0; i < 100; i++)
            {
                values[i] = i + 1.0; // 1 to 100
            }
            var measurements = CreateMeasurements(values);
            
            // Act
            var stats = Statistics.Calculate(measurements);
            
            // Assert
            stats.P95.Should().BeApproximately(95.0, 1.0);
            stats.P99.Should().BeApproximately(99.0, 1.0);
        }

        [Fact]
        public void Should_Handle_Empty_Measurements()
        {
            // Arrange
            var measurements = new List<Measurement>();
            
            // Act
            var stats = Statistics.Calculate(measurements);
            
            // Assert
            stats.Mean.Should().Be(0);
            stats.Median.Should().Be(0);
            stats.Min.Should().Be(0);
            stats.Max.Should().Be(0);
            stats.StdDev.Should().Be(0);
            stats.StdError.Should().Be(0);
            stats.P95.Should().Be(0);
            stats.P99.Should().Be(0);
            stats.OpsPerSecond.Should().Be(0);
        }

        [Fact]
        public void Should_Handle_Single_Measurement()
        {
            // Arrange
            var measurements = CreateMeasurements(new[] { 100.0 });
            
            // Act
            var stats = Statistics.Calculate(measurements);
            
            // Assert
            stats.Mean.Should().BeApproximately(100.0, 0.01);
            stats.Median.Should().BeApproximately(100.0, 0.01);
            stats.Min.Should().BeApproximately(100.0, 0.01);
            stats.Max.Should().BeApproximately(100.0, 0.01);
            stats.StdDev.Should().Be(0);
            stats.P95.Should().BeApproximately(100.0, 0.01);
            stats.P99.Should().BeApproximately(100.0, 0.01);
        }

        private List<Measurement> CreateMeasurements(double[] nanoseconds)
        {
            var measurements = new List<Measurement>();
            for (int i = 0; i < nanoseconds.Length; i++)
            {
                measurements.Add(new Measurement
                {
                    Iteration = i,
                    ElapsedNanoseconds = nanoseconds[i],
                    Operations = 1
                });
            }
            return measurements;
        }
    }
}
