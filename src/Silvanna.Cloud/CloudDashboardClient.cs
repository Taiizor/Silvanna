using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Silvanna.Core.Engine;

namespace Silvanna.Cloud
{
    /// <summary>
    /// Client for uploading benchmark results to cloud dashboard.
    /// </summary>
    public class CloudDashboardClient : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly CloudDashboardConfig _config;
        private readonly JsonSerializerOptions _jsonOptions;

        /// <summary>
        /// Initializes a new instance of the <see cref="CloudDashboardClient"/> class.
        /// </summary>
        public CloudDashboardClient(CloudDashboardConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(_config.ApiEndpoint),
                Timeout = TimeSpan.FromSeconds(30)
            };

            if (!string.IsNullOrEmpty(_config.ApiKey))
            {
                _httpClient.DefaultRequestHeaders.Add("X-API-Key", _config.ApiKey);
            }

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            };
        }

        /// <summary>
        /// Uploads benchmark results to the cloud dashboard.
        /// </summary>
        public async Task<CloudUploadResult> UploadResultsAsync(BenchmarkSummary summary, string? runName = null)
        {
            try
            {
                var payload = new CloudBenchmarkPayload
                {
                    RunId = Guid.NewGuid().ToString(),
                    RunName = runName ?? $"Run-{DateTime.UtcNow:yyyyMMdd-HHmmss}",
                    ProjectId = _config.ProjectId,
                    BranchName = _config.BranchName ?? "main",
                    CommitHash = _config.CommitHash ?? "unknown",
                    Timestamp = DateTime.UtcNow,
                    Environment = new CloudEnvironmentInfo
                    {
                        OS = summary.Environment.OS,
                        ProcessorCount = summary.Environment.ProcessorCount,
                        Runtime = summary.Environment.Runtime,
                        MachineName = summary.Environment.MachineName,
                        Architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString()
                    },
                    Results = ConvertResults(summary.Results),
                    Metadata = _config.Metadata
                };

                // Upload to dashboard
                var response = await _httpClient.PostAsJsonAsync("/api/v1/benchmarks", payload, _jsonOptions);
                
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<CloudUploadResult>(_jsonOptions);
                    if (result != null)
                    {
                        Console.WriteLine($"☁️ Results uploaded to dashboard: {result.DashboardUrl}");
                        return result;
                    }
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    throw new CloudDashboardException($"Upload failed: {response.StatusCode} - {error}");
                }
            }
            catch (HttpRequestException ex)
            {
                throw new CloudDashboardException($"Network error uploading to dashboard: {ex.Message}", ex);
            }
            catch (TaskCanceledException ex)
            {
                throw new CloudDashboardException("Upload timeout - dashboard may be unavailable", ex);
            }

            return new CloudUploadResult { Success = false };
        }

        /// <summary>
        /// Gets historical benchmark data from the cloud dashboard.
        /// </summary>
        public async Task<CloudHistoricalData> GetHistoricalDataAsync(string projectId, int days = 30)
        {
            try
            {
                var response = await _httpClient.GetAsync($"/api/v1/projects/{projectId}/history?days={days}");
                
                if (response.IsSuccessStatusCode)
                {
                    var data = await response.Content.ReadFromJsonAsync<CloudHistoricalData>(_jsonOptions);
                    return data ?? new CloudHistoricalData();
                }
                else
                {
                    throw new CloudDashboardException($"Failed to get historical data: {response.StatusCode}");
                }
            }
            catch (HttpRequestException ex)
            {
                throw new CloudDashboardException($"Network error getting historical data: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Creates a comparison report between runs.
        /// </summary>
        public async Task<string> CreateComparisonReportAsync(string baseRunId, string compareRunId)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("/api/v1/compare", new
                {
                    baseRunId,
                    compareRunId
                });

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ComparisonResult>(_jsonOptions);
                    return result?.ReportUrl ?? "";
                }
                else
                {
                    throw new CloudDashboardException($"Failed to create comparison: {response.StatusCode}");
                }
            }
            catch (HttpRequestException ex)
            {
                throw new CloudDashboardException($"Network error creating comparison: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Subscribes to performance alerts.
        /// </summary>
        public async Task<bool> SubscribeToAlertsAsync(AlertSubscription subscription)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("/api/v1/alerts/subscribe", subscription, _jsonOptions);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        private List<CloudBenchmarkResult> ConvertResults(List<BenchmarkResult> results)
        {
            return results.Where(r => r.IsSuccess).Select(r => new CloudBenchmarkResult
            {
                BenchmarkName = r.DisplayName,
                TypeName = r.BenchmarkInfo.Type.FullName ?? r.BenchmarkInfo.Type.Name,
                MethodName = r.BenchmarkInfo.Method.Name,
                Mean = r.Statistics.Mean,
                Median = r.Statistics.Median,
                Min = r.Statistics.Min,
                Max = r.Statistics.Max,
                StdDev = r.Statistics.StdDev,
                P95 = r.Statistics.P95,
                P99 = r.Statistics.P99,
                OpsPerSecond = r.Statistics.OpsPerSecond,
                MemoryAllocated = r.MemoryStatistics?.BytesAllocatedPerOperation ?? 0,
                Parameters = r.ParameterSet?.Values ?? new Dictionary<string, object?>()
            }).ToList();
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }

    /// <summary>
    /// Configuration for cloud dashboard integration.
    /// </summary>
    public class CloudDashboardConfig
    {
        /// <summary>
        /// Gets or sets the API endpoint URL.
        /// </summary>
        public string ApiEndpoint { get; set; } = "https://silvanna-dashboard.azurewebsites.net";

        /// <summary>
        /// Gets or sets the API key for authentication.
        /// </summary>
        public string? ApiKey { get; set; }

        /// <summary>
        /// Gets or sets the project ID.
        /// </summary>
        public string ProjectId { get; set; } = "";

        /// <summary>
        /// Gets or sets the branch name.
        /// </summary>
        public string? BranchName { get; set; }

        /// <summary>
        /// Gets or sets the commit hash.
        /// </summary>
        public string? CommitHash { get; set; }

        /// <summary>
        /// Gets or sets custom metadata.
        /// </summary>
        public Dictionary<string, object> Metadata { get; set; } = new();

        /// <summary>
        /// Gets or sets whether to automatically upload results.
        /// </summary>
        public bool AutoUpload { get; set; } = false;

        /// <summary>
        /// Gets or sets whether to enable real-time monitoring.
        /// </summary>
        public bool RealTimeMonitoring { get; set; } = false;
    }

    public class CloudBenchmarkPayload
    {
        public string RunId { get; set; } = "";
        public string RunName { get; set; } = "";
        public string ProjectId { get; set; } = "";
        public string BranchName { get; set; } = "";
        public string CommitHash { get; set; } = "";
        public DateTime Timestamp { get; set; }
        public CloudEnvironmentInfo Environment { get; set; } = new();
        public List<CloudBenchmarkResult> Results { get; set; } = new();
        public Dictionary<string, object> Metadata { get; set; } = new();
    }

    public class CloudEnvironmentInfo
    {
        public string OS { get; set; } = "";
        public int ProcessorCount { get; set; }
        public string Runtime { get; set; } = "";
        public string MachineName { get; set; } = "";
        public string Architecture { get; set; } = "";
    }

    public class CloudBenchmarkResult
    {
        public string BenchmarkName { get; set; } = "";
        public string TypeName { get; set; } = "";
        public string MethodName { get; set; } = "";
        public double Mean { get; set; }
        public double Median { get; set; }
        public double Min { get; set; }
        public double Max { get; set; }
        public double StdDev { get; set; }
        public double P95 { get; set; }
        public double P99 { get; set; }
        public double OpsPerSecond { get; set; }
        public long MemoryAllocated { get; set; }
        public Dictionary<string, object?> Parameters { get; set; } = new();
    }

    public class CloudUploadResult
    {
        public bool Success { get; set; }
        public string RunId { get; set; } = "";
        public string DashboardUrl { get; set; } = "";
        public string ComparisonUrl { get; set; } = "";
        public List<string> Warnings { get; set; } = new();
    }

    public class CloudHistoricalData
    {
        public string ProjectId { get; set; } = "";
        public List<HistoricalRun> Runs { get; set; } = new();
        public Dictionary<string, TrendData> Trends { get; set; } = new();
    }

    public class HistoricalRun
    {
        public string RunId { get; set; } = "";
        public string RunName { get; set; } = "";
        public DateTime Timestamp { get; set; }
        public string BranchName { get; set; } = "";
        public string CommitHash { get; set; } = "";
        public List<CloudBenchmarkResult> Results { get; set; } = new();
    }

    public class TrendData
    {
        public string BenchmarkName { get; set; } = "";
        public double Slope { get; set; }
        public double RSquared { get; set; }
        public string Direction { get; set; } = "";
        public double PercentChangePerDay { get; set; }
    }

    public class ComparisonResult
    {
        public string ReportUrl { get; set; } = "";
        public int Improvements { get; set; }
        public int Regressions { get; set; }
        public double AverageSpeedup { get; set; }
    }

    public class AlertSubscription
    {
        public string ProjectId { get; set; } = "";
        public string Email { get; set; } = "";
        public AlertType AlertTypes { get; set; }
        public double RegressionThreshold { get; set; } = 0.1;
    }

    [Flags]
    public enum AlertType
    {
        None = 0,
        Regression = 1,
        Improvement = 2,
        Anomaly = 4,
        All = Regression | Improvement | Anomaly
    }

    public class CloudDashboardException : Exception
    {
        public CloudDashboardException(string message) : base(message) { }
        public CloudDashboardException(string message, Exception innerException) : base(message, innerException) { }
    }
}
