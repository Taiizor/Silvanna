using Silvanna.Core.Engine;

namespace Silvanna.Core.Analysis
{
    /// <summary>
    /// Provides outlier detection methods for benchmark measurements.
    /// </summary>
    public static class OutlierDetector
    {
        /// <summary>
        /// Detects outliers using the Interquartile Range (IQR) method.
        /// </summary>
        public static OutlierAnalysis DetectOutliersIQR(List<Measurement> measurements, double factor = 1.5)
        {
            if (measurements.Count < 4)
            {
                return new OutlierAnalysis
                {
                    Method = "IQR",
                    CleanMeasurements = measurements,
                    Outliers = []
                };
            }

            List<double> values = measurements
                .Select(m => m.NanosecondsPerOperation)
                .OrderBy(v => v)
                .ToList();

            // Calculate quartiles
            double q1 = GetPercentile(values, 0.25);
            double q3 = GetPercentile(values, 0.75);
            double iqr = q3 - q1;

            // Calculate bounds
            double lowerBound = q1 - (factor * iqr);
            double upperBound = q3 + (factor * iqr);

            // Identify outliers
            List<Measurement> outliers = [];
            List<Measurement> clean = [];

            foreach (var measurement in measurements)
            {
                if (measurement.NanosecondsPerOperation < lowerBound ||
                    measurement.NanosecondsPerOperation > upperBound)
                {
                    outliers.Add(measurement);
                }
                else
                {
                    clean.Add(measurement);
                }
            }

            return new OutlierAnalysis
            {
                Method = "IQR",
                Q1 = q1,
                Q3 = q3,
                IQR = iqr,
                LowerBound = lowerBound,
                UpperBound = upperBound,
                CleanMeasurements = clean,
                Outliers = outliers,
                OutlierPercentage = (double)outliers.Count / measurements.Count * 100
            };
        }

        /// <summary>
        /// Detects outliers using the Modified Z-Score method.
        /// More robust than standard Z-score for non-normal distributions.
        /// </summary>
        public static OutlierAnalysis DetectOutliersModifiedZScore(List<Measurement> measurements, double threshold = 3.5)
        {
            if (measurements.Count < 3)
            {
                return new OutlierAnalysis
                {
                    Method = "ModifiedZScore",
                    CleanMeasurements = measurements,
                    Outliers = []
                };
            }

            List<double> values = measurements
                .Select(m => m.NanosecondsPerOperation)
                .ToList();

            // Calculate median
            double median = GetMedian(values);

            // Calculate Median Absolute Deviation (MAD)
            List<double> deviations = values.Select(v => Math.Abs(v - median)).ToList();
            double mad = GetMedian(deviations);

            // Avoid division by zero
            if (mad == 0)
            {
                // Use mean absolute deviation as fallback
                double mean = values.Average();
                mad = values.Select(v => Math.Abs(v - mean)).Average();

                if (mad == 0)
                {
                    // All values are identical
                    return new OutlierAnalysis
                    {
                        Method = "ModifiedZScore",
                        CleanMeasurements = measurements,
                        Outliers = []
                    };
                }
            }

            // Calculate modified Z-scores
            List<Measurement> outliers = [];
            List<Measurement> clean = [];

            foreach (var measurement in measurements)
            {
                double modifiedZScore = 0.6745 * (measurement.NanosecondsPerOperation - median) / mad;

                if (Math.Abs(modifiedZScore) > threshold)
                {
                    outliers.Add(measurement);
                }
                else
                {
                    clean.Add(measurement);
                }
            }

            return new OutlierAnalysis
            {
                Method = "ModifiedZScore",
                Median = median,
                MAD = mad,
                Threshold = threshold,
                CleanMeasurements = clean,
                Outliers = outliers,
                OutlierPercentage = (double)outliers.Count / measurements.Count * 100
            };
        }

        /// <summary>
        /// Detects outliers using Grubbs' test.
        /// Assumes normal distribution.
        /// </summary>
        public static OutlierAnalysis DetectOutliersGrubbs(List<Measurement> measurements, double alpha = 0.05)
        {
            if (measurements.Count < 7)
            {
                return new OutlierAnalysis
                {
                    Method = "Grubbs",
                    CleanMeasurements = measurements,
                    Outliers = []
                };
            }

            List<Measurement> clean = [.. measurements];
            List<Measurement> outliers = [];
            bool outlierDetected = true;

            while (outlierDetected && clean.Count >= 7)
            {
                List<double> values = clean.Select(m => m.NanosecondsPerOperation).ToList();
                double mean = values.Average();
                double stdDev = CalculateStandardDeviation(values, mean);

                if (stdDev == 0)
                {
                    break;
                }

                // Find the value furthest from the mean
                double maxDeviation = 0;
                Measurement? outlierCandidate = null;

                foreach (var measurement in clean)
                {
                    double deviation = Math.Abs(measurement.NanosecondsPerOperation - mean);
                    if (deviation > maxDeviation)
                    {
                        maxDeviation = deviation;
                        outlierCandidate = measurement;
                    }
                }

                if (outlierCandidate == null)
                {
                    break;
                }

                // Calculate Grubbs' statistic
                double g = maxDeviation / stdDev;

                // Critical value (simplified, should use t-distribution)
                int n = clean.Count;
                double tCritical = GetGrubbsCriticalValue(n, alpha);
                double gCritical = (n - 1) / Math.Sqrt(n) * Math.Sqrt(tCritical * tCritical / (n - 2 + (tCritical * tCritical)));

                if (g > gCritical)
                {
                    clean.Remove(outlierCandidate);
                    outliers.Add(outlierCandidate);
                }
                else
                {
                    outlierDetected = false;
                }
            }

            return new OutlierAnalysis
            {
                Method = "Grubbs",
                Alpha = alpha,
                CleanMeasurements = clean,
                Outliers = outliers,
                OutlierPercentage = (double)outliers.Count / measurements.Count * 100
            };
        }

        /// <summary>
        /// Applies multiple outlier detection methods and combines results.
        /// </summary>
        public static CombinedOutlierAnalysis DetectOutliersMultiMethod(List<Measurement> measurements)
        {
            var iqrAnalysis = DetectOutliersIQR(measurements);
            var modifiedZScoreAnalysis = DetectOutliersModifiedZScore(measurements);
            var grubbsAnalysis = DetectOutliersGrubbs(measurements);

            // Find consensus outliers (detected by at least 2 methods)
            Dictionary<Measurement, int> outlierCounts = [];

            foreach (var outlier in iqrAnalysis.Outliers)
            {
                outlierCounts[outlier] = outlierCounts.ContainsKey(outlier) ? outlierCounts[outlier] + 1 : 1;
            }

            foreach (var outlier in modifiedZScoreAnalysis.Outliers)
            {
                outlierCounts[outlier] = outlierCounts.ContainsKey(outlier) ? outlierCounts[outlier] + 1 : 1;
            }

            foreach (var outlier in grubbsAnalysis.Outliers)
            {
                outlierCounts[outlier] = outlierCounts.ContainsKey(outlier) ? outlierCounts[outlier] + 1 : 1;
            }

            List<Measurement> consensusOutliers = outlierCounts
                .Where(kvp => kvp.Value >= 2)
                .Select(kvp => kvp.Key)
                .ToList();

            List<Measurement> cleanMeasurements = measurements
                .Except(consensusOutliers)
                .ToList();

            return new CombinedOutlierAnalysis
            {
                IQRAnalysis = iqrAnalysis,
                ModifiedZScoreAnalysis = modifiedZScoreAnalysis,
                GrubbsAnalysis = grubbsAnalysis,
                ConsensusOutliers = consensusOutliers,
                CleanMeasurements = cleanMeasurements,
                OutlierPercentage = (double)consensusOutliers.Count / measurements.Count * 100
            };
        }

        private static double GetPercentile(List<double> sortedValues, double percentile)
        {
            int index = (int)Math.Ceiling(percentile * sortedValues.Count) - 1;
            return sortedValues[Math.Max(0, Math.Min(index, sortedValues.Count - 1))];
        }

        private static double GetMedian(List<double> values)
        {
            List<double> sorted = values.OrderBy(v => v).ToList();
            int mid = sorted.Count / 2;

            if (sorted.Count % 2 == 0)
            {
                return (sorted[mid - 1] + sorted[mid]) / 2;
            }

            return sorted[mid];
        }

        private static double CalculateStandardDeviation(List<double> values, double mean)
        {
            if (values.Count <= 1)
            {
                return 0;
            }

            double variance = values.Sum(v => Math.Pow(v - mean, 2)) / (values.Count - 1);
            return Math.Sqrt(variance);
        }

        private static double GetGrubbsCriticalValue(int n, double alpha)
        {
            // Simplified critical values for common sample sizes
            // In production, should use proper t-distribution
            Dictionary<int, double> criticalValues = new()
            {
                { 7, 2.020 }, { 8, 2.126 }, { 9, 2.215 }, { 10, 2.290 },
                { 11, 2.355 }, { 12, 2.412 }, { 13, 2.462 }, { 14, 2.507 },
                { 15, 2.549 }, { 20, 2.709 }, { 25, 2.822 }, { 30, 2.908 }
            };

            if (criticalValues.TryGetValue(n, out double value))
            {
                return value;
            }

            // Approximation for larger n
            if (n > 30)
            {
                return 2.908 + ((n - 30) * 0.002);
            }

            return 2.020; // Default to n=7
        }
    }

    /// <summary>
    /// Results of outlier detection analysis.
    /// </summary>
    public class OutlierAnalysis
    {
        public string Method { get; set; } = "";
        public List<Measurement> CleanMeasurements { get; set; } = [];
        public List<Measurement> Outliers { get; set; } = [];
        public double OutlierPercentage { get; set; }

        // IQR specific
        public double Q1 { get; set; }
        public double Q3 { get; set; }
        public double IQR { get; set; }
        public double LowerBound { get; set; }
        public double UpperBound { get; set; }

        // Modified Z-Score specific
        public double Median { get; set; }
        public double MAD { get; set; }
        public double Threshold { get; set; }

        // Grubbs specific
        public double Alpha { get; set; }
    }

    /// <summary>
    /// Combined results from multiple outlier detection methods.
    /// </summary>
    public class CombinedOutlierAnalysis
    {
        public OutlierAnalysis IQRAnalysis { get; set; } = new();
        public OutlierAnalysis ModifiedZScoreAnalysis { get; set; } = new();
        public OutlierAnalysis GrubbsAnalysis { get; set; } = new();
        public List<Measurement> ConsensusOutliers { get; set; } = [];
        public List<Measurement> CleanMeasurements { get; set; } = [];
        public double OutlierPercentage { get; set; }
    }
}
