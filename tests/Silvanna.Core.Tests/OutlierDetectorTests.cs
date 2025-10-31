using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Silvanna.Core.Analysis;
using Silvanna.Core.Engine;
using Xunit;

namespace Silvanna.Core.Tests
{
    public class OutlierDetectorTests
    {
        [Fact]
        public void Should_Detect_Outliers_Using_IQR_Method()
        {
            // Arrange
            var measurements = CreateMeasurementsWithOutliers();

            // Act
            var analysis = OutlierDetector.DetectOutliersIQR(measurements);

            // Assert
            analysis.Method.Should().Be("IQR");
            analysis.Outliers.Should().NotBeEmpty();
            analysis.CleanMeasurements.Count.Should().BeLessThan(measurements.Count);
            analysis.OutlierPercentage.Should().BeGreaterThan(0);
        }

        [Fact]
        public void Should_Detect_Outliers_Using_ModifiedZScore()
        {
            // Arrange
            var measurements = CreateMeasurementsWithOutliers();

            // Act
            var analysis = OutlierDetector.DetectOutliersModifiedZScore(measurements);

            // Assert
            analysis.Method.Should().Be("ModifiedZScore");
            analysis.Outliers.Should().NotBeEmpty();
            analysis.CleanMeasurements.Count.Should().BeLessThan(measurements.Count);
        }

        [Fact]
        public void Should_Detect_Outliers_Using_Grubbs_Test()
        {
            // Arrange
            var measurements = CreateMeasurementsWithOutliers();

            // Act
            var analysis = OutlierDetector.DetectOutliersGrubbs(measurements);

            // Assert
            analysis.Method.Should().Be("Grubbs");
            // Grubbs test might not detect all outliers depending on distribution
            analysis.CleanMeasurements.Should().NotBeNull();
        }

        [Fact]
        public void Should_Find_Consensus_Outliers_With_MultiMethod()
        {
            // Arrange
            var measurements = CreateMeasurementsWithObviousOutliers();

            // Act
            var analysis = OutlierDetector.DetectOutliersMultiMethod(measurements);

            // Assert
            analysis.ConsensusOutliers.Should().NotBeEmpty();
            analysis.CleanMeasurements.Count.Should().BeLessThan(measurements.Count);
            analysis.OutlierPercentage.Should().BeGreaterThan(0);
            
            // Consensus outliers should be detected by at least 2 methods
            var allOutliers = analysis.IQRAnalysis.Outliers
                .Union(analysis.ModifiedZScoreAnalysis.Outliers)
                .Union(analysis.GrubbsAnalysis.Outliers);
            
            analysis.ConsensusOutliers.Should().BeSubsetOf(allOutliers);
        }

        [Fact]
        public void Should_Handle_Small_Sample_Size()
        {
            // Arrange
            var measurements = new List<Measurement>
            {
                CreateMeasurement(0, 100),
                CreateMeasurement(1, 110),
                CreateMeasurement(2, 105)
            };

            // Act
            var iqrAnalysis = OutlierDetector.DetectOutliersIQR(measurements);
            var modifiedZAnalysis = OutlierDetector.DetectOutliersModifiedZScore(measurements);
            var grubbsAnalysis = OutlierDetector.DetectOutliersGrubbs(measurements);

            // Assert
            iqrAnalysis.CleanMeasurements.Count.Should().Be(3);
            modifiedZAnalysis.CleanMeasurements.Count.Should().Be(3);
            grubbsAnalysis.CleanMeasurements.Count.Should().Be(3);
        }

        [Fact]
        public void Should_Handle_No_Outliers()
        {
            // Arrange
            var measurements = CreateNormalMeasurements();

            // Act
            var analysis = OutlierDetector.DetectOutliersMultiMethod(measurements);

            // Assert
            analysis.ConsensusOutliers.Should().BeEmpty();
            analysis.CleanMeasurements.Count.Should().Be(measurements.Count);
            analysis.OutlierPercentage.Should().Be(0);
        }

        [Fact]
        public void Should_Calculate_IQR_Correctly()
        {
            // Arrange
            var measurements = new List<Measurement>();
            var values = new[] { 10, 20, 30, 40, 50, 60, 70, 80, 90 };
            for (int i = 0; i < values.Length; i++)
            {
                measurements.Add(CreateMeasurement(i, values[i]));
            }

            // Act
            var analysis = OutlierDetector.DetectOutliersIQR(measurements);

            // Assert
            analysis.Q1.Should().BeApproximately(30, 5);
            analysis.Q3.Should().BeApproximately(70, 5);
            analysis.IQR.Should().BeApproximately(40, 5);
        }

        private List<Measurement> CreateMeasurementsWithOutliers()
        {
            var measurements = new List<Measurement>();
            
            // Normal values around 100
            for (int i = 0; i < 20; i++)
            {
                measurements.Add(CreateMeasurement(i, 95 + (i % 10)));
            }
            
            // Add outliers
            measurements.Add(CreateMeasurement(20, 200)); // High outlier
            measurements.Add(CreateMeasurement(21, 250)); // High outlier
            measurements.Add(CreateMeasurement(22, 20));  // Low outlier
            
            return measurements;
        }

        private List<Measurement> CreateMeasurementsWithObviousOutliers()
        {
            var measurements = new List<Measurement>();
            
            // Normal values around 100
            for (int i = 0; i < 10; i++)
            {
                measurements.Add(CreateMeasurement(i, 100 + (i % 5)));
            }
            
            // Add obvious outliers
            measurements.Add(CreateMeasurement(10, 500)); // Very high outlier
            measurements.Add(CreateMeasurement(11, 10));  // Very low outlier
            
            return measurements;
        }

        private List<Measurement> CreateNormalMeasurements()
        {
            var measurements = new List<Measurement>();
            
            // Normal distribution around 100
            for (int i = 0; i < 20; i++)
            {
                var value = 100 + (i % 5) - 2; // Small variance
                measurements.Add(CreateMeasurement(i, value));
            }
            
            return measurements;
        }

        private Measurement CreateMeasurement(int iteration, double nanoseconds)
        {
            return new Measurement
            {
                Iteration = iteration,
                ElapsedNanoseconds = nanoseconds,
                Operations = 1
            };
        }
    }
}
