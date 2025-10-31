using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Silvanna.Attributes;
using Silvanna.Core.Configuration;

namespace Silvanna.Core.Engine.ProcessIsolation
{
    /// <summary>
    /// Executes benchmarks in isolated processes for accurate measurements.
    /// </summary>
    public class IsolatedBenchmarkExecutor
    {
        private readonly BenchmarkConfig _config;
        private readonly string _runnerExecutablePath;

        /// <summary>
        /// Initializes a new instance of the <see cref="IsolatedBenchmarkExecutor"/> class.
        /// </summary>
        public IsolatedBenchmarkExecutor(BenchmarkConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _runnerExecutablePath = GetOrCreateRunnerExecutable();
        }

        /// <summary>
        /// Executes a benchmark in an isolated process.
        /// </summary>
        public async Task<IsolatedExecutionResult> ExecuteAsync(BenchmarkInfo benchmark, ParameterSet? parameterSet = null)
        {
            var request = new IsolatedExecutionRequest
            {
                AssemblyPath = benchmark.Type.Assembly.Location,
                TypeName = benchmark.Type.FullName ?? benchmark.Type.Name,
                MethodName = benchmark.Method.Name,
                WarmupCount = _config.WarmupCount,
                IterationCount = _config.IterationCount,
                CollectMemoryStats = _config.CollectMemoryStats,
                Parameters = parameterSet?.Values ?? new Dictionary<string, object?>()
            };

            // Serialize setup/cleanup methods if present
            if (benchmark.SetupMethod != null)
            {
                request.SetupMethodName = benchmark.SetupMethod.Name;
            }
            if (benchmark.CleanupMethod != null)
            {
                request.CleanupMethodName = benchmark.CleanupMethod.Name;
            }

            // Create temporary files for communication
            var requestPath = Path.GetTempFileName();
            var responsePath = Path.GetTempFileName();

            try
            {
                // Write request to file
                await WriteRequestAsync(requestPath, request);

                // Start isolated process
                var processInfo = new ProcessStartInfo
                {
                    FileName = "dotnet",
                    Arguments = $"\"{_runnerExecutablePath}\" \"{requestPath}\" \"{responsePath}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetDirectoryName(benchmark.Type.Assembly.Location)
                };

                using var process = new Process { StartInfo = processInfo };
                
                var outputBuilder = new StringBuilder();
                var errorBuilder = new StringBuilder();
                
                process.OutputDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        outputBuilder.AppendLine(e.Data);
                        Console.WriteLine($"  [Isolated] {e.Data}");
                    }
                };
                
                process.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        errorBuilder.AppendLine(e.Data);
                        Console.WriteLine($"  [Error] {e.Data}");
                    }
                };

                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                // Wait for process with timeout
                var timeout = TimeSpan.FromSeconds(Math.Max(60, _config.IterationCount * 10));
                var completed = await Task.Run(() => process.WaitForExit((int)timeout.TotalMilliseconds));

                if (!completed)
                {
                    process.Kill();
                    throw new TimeoutException($"Benchmark execution timed out after {timeout.TotalSeconds} seconds");
                }

                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException($"Isolated process failed with exit code {process.ExitCode}:\n{errorBuilder}");
                }

                // Read response
                if (!File.Exists(responsePath))
                {
                    throw new InvalidOperationException("Response file not found. Process output:\n" + outputBuilder);
                }

                return await ReadResponseAsync(responsePath);
            }
            finally
            {
                // Cleanup temporary files
                TryDeleteFile(requestPath);
                TryDeleteFile(responsePath);
            }
        }

        private string GetOrCreateRunnerExecutable()
        {
            // For now, return the path to a runner assembly that we'll create
            var runnerPath = Path.Combine(
                Path.GetDirectoryName(typeof(IsolatedBenchmarkExecutor).Assembly.Location) ?? "",
                "Silvanna.IsolatedRunner.dll");

            if (!File.Exists(runnerPath))
            {
                // In production, this would be a separate project
                // For now, we'll use a placeholder
                return typeof(IsolatedBenchmarkExecutor).Assembly.Location;
            }

            return runnerPath;
        }

        private async Task WriteRequestAsync(string path, IsolatedExecutionRequest request)
        {
            var json = JsonSerializer.Serialize(request, new JsonSerializerOptions { WriteIndented = true });
#if NET5_0_OR_GREATER
            await File.WriteAllTextAsync(path, json);
#else
            await Task.Run(() => File.WriteAllText(path, json));
#endif
        }

        private async Task<IsolatedExecutionResult> ReadResponseAsync(string path)
        {
#if NET5_0_OR_GREATER
            var json = await File.ReadAllTextAsync(path);
#else
            var json = await Task.Run(() => File.ReadAllText(path));
#endif
            return JsonSerializer.Deserialize<IsolatedExecutionResult>(json) 
                ?? throw new InvalidOperationException("Failed to deserialize response");
        }

        private void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    /// <summary>
    /// Request for isolated benchmark execution.
    /// </summary>
    public class IsolatedExecutionRequest
    {
        public string AssemblyPath { get; set; } = "";
        public string TypeName { get; set; } = "";
        public string MethodName { get; set; } = "";
        public string? SetupMethodName { get; set; }
        public string? CleanupMethodName { get; set; }
        public int WarmupCount { get; set; }
        public int IterationCount { get; set; }
        public bool CollectMemoryStats { get; set; }
        public Dictionary<string, object?> Parameters { get; set; } = new();
    }

    /// <summary>
    /// Result from isolated benchmark execution.
    /// </summary>
    public class IsolatedExecutionResult
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public List<IsolatedMeasurement> Measurements { get; set; } = new();
        public IsolatedMemoryStatistics? MemoryStatistics { get; set; }
        public long ProcessMemoryPeak { get; set; }
        public long ProcessWorkingSet { get; set; }
        public double ProcessCpuTime { get; set; }
    }

    /// <summary>
    /// Isolated measurement data.
    /// </summary>
    public class IsolatedMeasurement
    {
        public int Iteration { get; set; }
        public double ElapsedNanoseconds { get; set; }
        public long Operations { get; set; }
    }

    /// <summary>
    /// Isolated memory statistics.
    /// </summary>
    public class IsolatedMemoryStatistics
    {
        public long BytesAllocatedPerOperation { get; set; }
        public double Gen0CollectionsPer1000 { get; set; }
        public double Gen1CollectionsPer1000 { get; set; }
        public double Gen2CollectionsPer1000 { get; set; }
    }
}
