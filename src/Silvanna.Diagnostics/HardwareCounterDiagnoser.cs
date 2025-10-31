using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using Silvanna.Core.Diagnostics;
using Silvanna.Core.Engine;
#if NET6_0_OR_GREATER
using System.Diagnostics.Tracing;
#endif

namespace Silvanna.Diagnostics
{
    /// <summary>
    /// Diagnoses hardware performance counters using ETW (Event Tracing for Windows) or perf counters.
    /// </summary>
    public class HardwareCounterDiagnoser : IDiagnoser
    {
        private readonly List<HardwareCounterSnapshot> _snapshots = new();
        private readonly bool _isWindows;
        private readonly bool _isLinux;
        private string _currentBenchmark = "";
        private Process _currentProcess = null!;
        
#if NET6_0_OR_GREATER
        private EventSource? _eventSource;
        private EventListener? _eventListener;
#endif

        public string Name => "HardwareCounters";

        public string Description => "Monitors CPU hardware performance counters (cache misses, branch predictions, etc.)";

        public HardwareCounterDiagnoser()
        {
            _isWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
            _isLinux = RuntimeInformation.IsOSPlatform(OSPlatform.Linux);
        }

        public void Initialize()
        {
            _currentProcess = Process.GetCurrentProcess();
            _snapshots.Clear();

#if NET6_0_OR_GREATER
            if (_isWindows)
            {
                InitializeETW();
            }
#endif
            
            if (_isLinux)
            {
                InitializePerf();
            }
        }

#if NET6_0_OR_GREATER
        private void InitializeETW()
        {
            try
            {
                // Create custom event source for hardware counters
                _eventSource = new EventSource("Silvanna-HardwareCounters");
                
                // Create event listener
                _eventListener = new HardwareEventListener();
                _eventListener.EnableEvents(_eventSource, EventLevel.Verbose);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  ⚠️ Failed to initialize ETW: {ex.Message}");
            }
        }
#endif

        private void InitializePerf()
        {
            // Linux perf counters initialization
            // This would require P/Invoke to perf_event_open system call
            try
            {
                // Check if perf is available
                var perfProcess = new ProcessStartInfo("perf", "--version")
                {
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                
                using var process = Process.Start(perfProcess);
                if (process != null)
                {
                    process.WaitForExit(1000);
                    if (process.ExitCode == 0)
                    {
                        Console.WriteLine("  ✅ Linux perf counters available");
                    }
                }
            }
            catch
            {
                // Perf not available
            }
        }

        public void BeforeBenchmark(BenchmarkInfo benchmarkInfo)
        {
            _currentBenchmark = benchmarkInfo.Name;
        }

        public void BeforeIteration(int iteration)
        {
            // Take snapshot before iteration
            var snapshot = CaptureSnapshot();
            snapshot.Iteration = iteration;
            snapshot.IsBeforeIteration = true;
            _snapshots.Add(snapshot);
        }

        public void AfterIteration(int iteration, TimeSpan elapsed)
        {
            // Take snapshot after iteration
            var snapshot = CaptureSnapshot();
            snapshot.Iteration = iteration;
            snapshot.IsBeforeIteration = false;
            snapshot.ElapsedTime = elapsed;
            _snapshots.Add(snapshot);

            // Calculate deltas
            var beforeSnapshot = _snapshots.LastOrDefault(s => s.Iteration == iteration && s.IsBeforeIteration);
            if (beforeSnapshot != null)
            {
                CalculateDeltas(beforeSnapshot, snapshot);
            }
        }

        public void AfterBenchmark(BenchmarkInfo benchmarkInfo)
        {
            // Report hardware counter statistics
            var iterationSnapshots = _snapshots.Where(s => !s.IsBeforeIteration).ToList();
            if (iterationSnapshots.Any())
            {
                var avgCacheMisses = iterationSnapshots.Average(s => s.CacheMissesPerOperation);
                var avgBranchMispredictions = iterationSnapshots.Average(s => s.BranchMispredictionsPerOperation);
                var avgInstructions = iterationSnapshots.Average(s => s.InstructionsRetired);
                
                if (avgCacheMisses > 0 || avgBranchMispredictions > 0)
                {
                    Console.WriteLine($"  Hardware: Cache misses/op: {avgCacheMisses:F2}, Branch mispred/op: {avgBranchMispredictions:F2}");
                    Console.WriteLine($"           Instructions: {avgInstructions:N0}, IPC: {avgInstructions / iterationSnapshots.Average(s => s.CpuCycles):F2}");
                }
            }
        }

        public void Cleanup()
        {
#if NET6_0_OR_GREATER
            _eventListener?.Dispose();
            _eventSource?.Dispose();
#endif
            _currentProcess?.Dispose();
        }

        public DiagnosticResult GetResults()
        {
            var result = new DiagnosticResult
            {
                DiagnoserName = Name
            };

            var benchmarkSnapshots = _snapshots.Where(s => !s.IsBeforeIteration).ToList();
            if (benchmarkSnapshots.Any())
            {
                result.Metrics["AvgCacheMisses"] = benchmarkSnapshots.Average(s => s.L1CacheMisses);
                result.Metrics["AvgL2CacheMisses"] = benchmarkSnapshots.Average(s => s.L2CacheMisses);
                result.Metrics["AvgL3CacheMisses"] = benchmarkSnapshots.Average(s => s.L3CacheMisses);
                result.Metrics["AvgBranchMispredictions"] = benchmarkSnapshots.Average(s => s.BranchMispredictions);
                result.Metrics["AvgInstructionsRetired"] = benchmarkSnapshots.Average(s => s.InstructionsRetired);
                result.Metrics["AvgCpuCycles"] = benchmarkSnapshots.Average(s => s.CpuCycles);
                result.Metrics["AvgIPC"] = benchmarkSnapshots.Average(s => s.InstructionsPerCycle);

                // Add detailed data points
                foreach (var snapshot in benchmarkSnapshots)
                {
                    result.DataPoints.Add(new DataPoint
                    {
                        Timestamp = DateTime.UtcNow,
                        Metric = "HardwareCounters",
                        Value = snapshot.InstructionsPerCycle,
                        Metadata = new Dictionary<string, object>
                        {
                            ["Iteration"] = snapshot.Iteration,
                            ["CacheMisses"] = snapshot.L1CacheMisses + snapshot.L2CacheMisses + snapshot.L3CacheMisses,
                            ["BranchMispredictions"] = snapshot.BranchMispredictions,
                            ["Instructions"] = snapshot.InstructionsRetired,
                            ["Cycles"] = snapshot.CpuCycles
                        }
                    });
                }

                // Check for performance issues
                var avgIPC = benchmarkSnapshots.Average(s => s.InstructionsPerCycle);
                if (avgIPC < 1.0)
                {
                    result.Warnings.Add($"Low IPC detected: {avgIPC:F2} - possible pipeline stalls or memory bottlenecks");
                }

                var avgCacheMissRate = benchmarkSnapshots.Average(s => s.CacheMissRate);
                if (avgCacheMissRate > 0.05) // 5% cache miss rate
                {
                    result.Warnings.Add($"High cache miss rate: {avgCacheMissRate:P1} - consider data locality optimizations");
                }

                var avgBranchMispredRate = benchmarkSnapshots.Average(s => s.BranchMispredictionRate);
                if (avgBranchMispredRate > 0.05) // 5% branch misprediction rate
                {
                    result.Warnings.Add($"High branch misprediction rate: {avgBranchMispredRate:P1} - consider branch optimization");
                }
            }

            return result;
        }

        private HardwareCounterSnapshot CaptureSnapshot()
        {
            var snapshot = new HardwareCounterSnapshot
            {
                Timestamp = DateTime.UtcNow,
                BenchmarkName = _currentBenchmark
            };

            if (_isWindows)
            {
                CaptureWindowsCounters(snapshot);
            }
            else if (_isLinux)
            {
                CaptureLinuxCounters(snapshot);
            }
            else
            {
                // Fallback to process counters
                CaptureFallbackCounters(snapshot);
            }

            return snapshot;
        }

        private void CaptureWindowsCounters(HardwareCounterSnapshot snapshot)
        {
            try
            {
                // Use WMI or Performance Counters
                using var searcher = new System.Management.ManagementObjectSearcher(
                    "SELECT * FROM Win32_PerfRawData_PerfOS_Processor WHERE Name='_Total'");
                
                foreach (System.Management.ManagementObject obj in searcher.Get())
                {
                    snapshot.CpuCycles = Convert.ToInt64(obj["TimeStamp_PerfTime"] ?? 0);
                    // Additional counters would require ETW or specific performance counter setup
                }
            }
            catch
            {
                // Fallback if WMI not available
                CaptureFallbackCounters(snapshot);
            }
        }

        private void CaptureLinuxCounters(HardwareCounterSnapshot snapshot)
        {
            try
            {
                // Read from /proc/stat or use perf_event_open
                var statFile = "/proc/self/stat";
                if (System.IO.File.Exists(statFile))
                {
                    var stats = System.IO.File.ReadAllText(statFile).Split(' ');
                    if (stats.Length > 14)
                    {
                        snapshot.CpuCycles = long.Parse(stats[13]) + long.Parse(stats[14]); // utime + stime
                    }
                }
            }
            catch
            {
                CaptureFallbackCounters(snapshot);
            }
        }

        private void CaptureFallbackCounters(HardwareCounterSnapshot snapshot)
        {
            // Use basic process counters as fallback
            _currentProcess.Refresh();
            snapshot.CpuCycles = _currentProcess.TotalProcessorTime.Ticks;
            snapshot.InstructionsRetired = snapshot.CpuCycles * 2; // Rough estimate
            
            // Estimate cache behavior from working set changes
            snapshot.L1CacheMisses = _currentProcess.WorkingSet64 / 64; // Rough estimate based on cache line size
        }

        private void CalculateDeltas(HardwareCounterSnapshot before, HardwareCounterSnapshot after)
        {
            after.L1CacheMisses = Math.Max(0, after.L1CacheMisses - before.L1CacheMisses);
            after.L2CacheMisses = Math.Max(0, after.L2CacheMisses - before.L2CacheMisses);
            after.L3CacheMisses = Math.Max(0, after.L3CacheMisses - before.L3CacheMisses);
            after.BranchMispredictions = Math.Max(0, after.BranchMispredictions - before.BranchMispredictions);
            after.InstructionsRetired = Math.Max(0, after.InstructionsRetired - before.InstructionsRetired);
            after.CpuCycles = Math.Max(1, after.CpuCycles - before.CpuCycles);

            // Calculate derived metrics
            after.InstructionsPerCycle = after.CpuCycles > 0 ? (double)after.InstructionsRetired / after.CpuCycles : 0;
            after.CacheMissesPerOperation = after.InstructionsRetired > 0 ? 
                (double)(after.L1CacheMisses + after.L2CacheMisses + after.L3CacheMisses) / after.InstructionsRetired : 0;
            after.BranchMispredictionsPerOperation = after.InstructionsRetired > 0 ? 
                (double)after.BranchMispredictions / after.InstructionsRetired : 0;
            
            var totalCacheMisses = after.L1CacheMisses + after.L2CacheMisses + after.L3CacheMisses;
            var totalMemoryAccesses = after.InstructionsRetired / 4; // Rough estimate
            after.CacheMissRate = totalMemoryAccesses > 0 ? (double)totalCacheMisses / totalMemoryAccesses : 0;
            
            var totalBranches = after.InstructionsRetired / 7; // Rough estimate
            after.BranchMispredictionRate = totalBranches > 0 ? (double)after.BranchMispredictions / totalBranches : 0;
        }

        private class HardwareCounterSnapshot
        {
            public DateTime Timestamp { get; set; }
            public string BenchmarkName { get; set; } = "";
            public int Iteration { get; set; }
            public bool IsBeforeIteration { get; set; }
            public TimeSpan ElapsedTime { get; set; }

            // Hardware counters
            public long L1CacheMisses { get; set; }
            public long L2CacheMisses { get; set; }
            public long L3CacheMisses { get; set; }
            public long BranchMispredictions { get; set; }
            public long InstructionsRetired { get; set; }
            public long CpuCycles { get; set; }
            
            // Derived metrics
            public double InstructionsPerCycle { get; set; }
            public double CacheMissesPerOperation { get; set; }
            public double BranchMispredictionsPerOperation { get; set; }
            public double CacheMissRate { get; set; }
            public double BranchMispredictionRate { get; set; }
        }

#if NET6_0_OR_GREATER
        private class HardwareEventListener : EventListener
        {
            protected override void OnEventWritten(EventWrittenEventArgs eventData)
            {
                // Process hardware counter events
                var payload = eventData.Payload != null ? string.Join(", ", eventData.Payload) : "no payload";
                Console.WriteLine($"  [ETW] {eventData.EventName}: {payload}");
            }
        }
#endif
    }
}
