using Silvanna.Core.Diagnostics;
using Silvanna.Core.Engine;
using System.Diagnostics;

namespace Silvanna.Diagnostics
{
    /// <summary>
    /// Diagnoser that monitors threading and concurrency metrics during benchmark execution.
    /// </summary>
    public class ThreadingDiagnoser : IDiagnoser
    {
        private readonly Dictionary<string, List<ThreadSnapshot>> _snapshots = [];
        private string _currentBenchmark = "";
        private Process _currentProcess = null!;

        public string Name => "Threading";

        public string Description => "Monitors thread count, context switches, and CPU usage";

        public void Initialize()
        {
            _currentProcess = Process.GetCurrentProcess();
            _snapshots.Clear();
        }

        public void BeforeBenchmark(BenchmarkInfo benchmarkInfo)
        {
            _currentBenchmark = benchmarkInfo.Name;
            _snapshots[_currentBenchmark] = [];
        }

        public void BeforeIteration(int iteration)
        {
            // Force a garbage collection to get clean measurements
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Thread.Yield();
        }

        public void AfterIteration(int iteration, TimeSpan elapsed)
        {
            _currentProcess.Refresh();

            ThreadSnapshot snapshot = new()
            {
                Iteration = iteration,
                Elapsed = elapsed,
                ThreadCount = _currentProcess.Threads.Count,
                WorkingSet = _currentProcess.WorkingSet64,
                PrivateMemory = _currentProcess.PrivateMemorySize64,
                VirtualMemory = _currentProcess.VirtualMemorySize64,
                UserProcessorTime = _currentProcess.UserProcessorTime,
                TotalProcessorTime = _currentProcess.TotalProcessorTime
            };

            // Get thread pool information
            ThreadPool.GetAvailableThreads(out int workerThreads, out int ioThreads);
            ThreadPool.GetMinThreads(out int minWorkerThreads, out int minIoThreads);
            ThreadPool.GetMaxThreads(out int maxWorkerThreads, out int maxIoThreads);

            snapshot.AvailableWorkerThreads = workerThreads;
            snapshot.AvailableIoThreads = ioThreads;
            snapshot.MinWorkerThreads = minWorkerThreads;
            snapshot.MinIoThreads = minIoThreads;
            snapshot.MaxWorkerThreads = maxWorkerThreads;
            snapshot.MaxIoThreads = maxIoThreads;

            if (_snapshots.ContainsKey(_currentBenchmark))
            {
                _snapshots[_currentBenchmark].Add(snapshot);
            }
        }

        public void AfterBenchmark(BenchmarkInfo benchmarkInfo)
        {
            // Calculate average metrics for the benchmark
            if (_snapshots.ContainsKey(_currentBenchmark) && _snapshots[_currentBenchmark].Count > 0)
            {
                List<ThreadSnapshot> snapshots = _snapshots[_currentBenchmark];
                var avgThreadCount = snapshots.Average(s => s.ThreadCount);
                var maxThreadCount = snapshots.Max(s => s.ThreadCount);
                var minThreadCount = snapshots.Min(s => s.ThreadCount);

                Console.WriteLine($"  Threading: Avg threads: {avgThreadCount:F1}, Min: {minThreadCount}, Max: {maxThreadCount}");
            }
        }

        public void Cleanup()
        {
            _currentProcess?.Dispose();
        }

        public DiagnosticResult GetResults()
        {
            DiagnosticResult result = new()
            {
                DiagnoserName = Name
            };

            foreach (KeyValuePair<string, List<ThreadSnapshot>> kvp in _snapshots)
            {
                var benchmark = kvp.Key;
                List<ThreadSnapshot> snapshots = kvp.Value;
                if (snapshots.Count == 0)
                {
                    continue;
                }

                var prefix = $"{benchmark}.";

                // Calculate aggregated metrics
                result.Metrics[$"{prefix}AvgThreadCount"] = snapshots.Average(s => s.ThreadCount);
                result.Metrics[$"{prefix}MaxThreadCount"] = snapshots.Max(s => s.ThreadCount);
                result.Metrics[$"{prefix}MinThreadCount"] = snapshots.Min(s => s.ThreadCount);
                result.Metrics[$"{prefix}AvgWorkingSet"] = snapshots.Average(s => s.WorkingSet);
                result.Metrics[$"{prefix}MaxWorkingSet"] = snapshots.Max(s => s.WorkingSet);
                result.Metrics[$"{prefix}AvgPrivateMemory"] = snapshots.Average(s => s.PrivateMemory);

                // Add detailed data points
                foreach (ThreadSnapshot snapshot in snapshots)
                {
                    result.DataPoints.Add(new DataPoint
                    {
                        Timestamp = DateTime.UtcNow,
                        Metric = $"{benchmark}.ThreadCount",
                        Value = snapshot.ThreadCount,
                        Metadata = new Dictionary<string, object>
                        {
                            ["Iteration"] = snapshot.Iteration,
                            ["WorkingSet"] = snapshot.WorkingSet,
                            ["AvailableWorkerThreads"] = snapshot.AvailableWorkerThreads,
                            ["AvailableIoThreads"] = snapshot.AvailableIoThreads
                        }
                    });
                }

                // Check for potential issues
                if (snapshots.Max(s => s.ThreadCount) > 100)
                {
                    result.Warnings.Add($"High thread count detected in {benchmark}: {snapshots.Max(s => s.ThreadCount)}");
                }

                var memoryGrowth = snapshots.Last().WorkingSet - snapshots.First().WorkingSet;
                if (memoryGrowth > 100 * 1024 * 1024) // 100MB
                {
                    result.Warnings.Add($"Significant memory growth in {benchmark}: {memoryGrowth / (1024 * 1024):F1} MB");
                }
            }

            return result;
        }

        private class ThreadSnapshot
        {
            public int Iteration { get; set; }
            public TimeSpan Elapsed { get; set; }
            public int ThreadCount { get; set; }
            public long WorkingSet { get; set; }
            public long PrivateMemory { get; set; }
            public long VirtualMemory { get; set; }
            public TimeSpan UserProcessorTime { get; set; }
            public TimeSpan TotalProcessorTime { get; set; }
            public int AvailableWorkerThreads { get; set; }
            public int AvailableIoThreads { get; set; }
            public int MinWorkerThreads { get; set; }
            public int MinIoThreads { get; set; }
            public int MaxWorkerThreads { get; set; }
            public int MaxIoThreads { get; set; }
        }
    }
}
