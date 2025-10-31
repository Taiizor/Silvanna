using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Silvanna.Core.Diagnostics;
using Silvanna.Core.Engine;

namespace Silvanna.Diagnostics
{
    /// <summary>
    /// Diagnoser that monitors JIT compilation events and method inlining.
    /// </summary>
    public class JitDiagnoser : IDiagnoser
    {
        private readonly Dictionary<string, JitInfo> _jitInfo = new();
        private string _currentBenchmark = "";
        private long _initialJitTime;
        private readonly List<MethodInfo> _monitoredMethods = new();

        public string Name => "JIT";

        public string Description => "Monitors JIT compilation time and method inlining";

        public void Initialize()
        {
            _jitInfo.Clear();
            _monitoredMethods.Clear();
            
            // Get initial JIT time (if available in .NET 6+)
            try
            {
                var process = Process.GetCurrentProcess();
#if NET5_0_OR_GREATER
                _initialJitTime = Environment.TickCount64;
#else
                _initialJitTime = Environment.TickCount;
#endif
            }
            catch
            {
                _initialJitTime = 0;
            }
        }

        public void BeforeBenchmark(BenchmarkInfo benchmarkInfo)
        {
            _currentBenchmark = benchmarkInfo.Name;
            _jitInfo[_currentBenchmark] = new JitInfo
            {
                BenchmarkName = _currentBenchmark,
                Method = benchmarkInfo.Method
            };

            // Ensure the method is JIT compiled
            RuntimeHelpers.PrepareMethod(benchmarkInfo.Method.MethodHandle);

            // Check if method is compiled
            var methodPtr = benchmarkInfo.Method.MethodHandle.GetFunctionPointer();
            _jitInfo[_currentBenchmark].IsCompiled = methodPtr != IntPtr.Zero;

            // Analyze method attributes
            AnalyzeMethodAttributes(benchmarkInfo.Method, _jitInfo[_currentBenchmark]);

            // Store methods for monitoring
            _monitoredMethods.Add(benchmarkInfo.Method);
            if (benchmarkInfo.SetupMethod != null)
                _monitoredMethods.Add(benchmarkInfo.SetupMethod);
            if (benchmarkInfo.CleanupMethod != null)
                _monitoredMethods.Add(benchmarkInfo.CleanupMethod);
        }

        public void BeforeIteration(int iteration)
        {
            // First iteration might trigger additional JIT compilation
            if (iteration == 0 && _jitInfo.ContainsKey(_currentBenchmark))
            {
#if NET5_0_OR_GREATER
                _jitInfo[_currentBenchmark].StartJitTime = Environment.TickCount64;
#else
                _jitInfo[_currentBenchmark].StartJitTime = Environment.TickCount;
#endif
            }
        }

        public void AfterIteration(int iteration, TimeSpan elapsed)
        {
            if (iteration == 0 && _jitInfo.ContainsKey(_currentBenchmark))
            {
#if NET5_0_OR_GREATER
                _jitInfo[_currentBenchmark].EndJitTime = Environment.TickCount64;
#else
                _jitInfo[_currentBenchmark].EndJitTime = Environment.TickCount;
#endif
                _jitInfo[_currentBenchmark].FirstIterationTime = elapsed;
            }
            else if (_jitInfo.ContainsKey(_currentBenchmark))
            {
                // Compare with first iteration to detect JIT impact
                _jitInfo[_currentBenchmark].SubsequentIterationTimes.Add(elapsed);
            }
        }

        public void AfterBenchmark(BenchmarkInfo benchmarkInfo)
        {
            if (_jitInfo.ContainsKey(_currentBenchmark))
            {
                var info = _jitInfo[_currentBenchmark];
                
                // Calculate JIT overhead
                if (info.SubsequentIterationTimes.Count > 0)
                {
                    var avgSubsequent = info.SubsequentIterationTimes.Average(t => t.TotalMilliseconds);
                    var firstIteration = info.FirstIterationTime.TotalMilliseconds;
                    info.JitOverhead = Math.Max(0, firstIteration - avgSubsequent);

                    if (info.JitOverhead > 0.1) // More than 0.1ms overhead
                    {
                        Console.WriteLine($"  JIT: First iteration overhead: {info.JitOverhead:F2}ms");
                    }
                }

                // Report inlining status
                if (!info.IsInlinable)
                {
                    Console.WriteLine($"  JIT: Method not inlinable - {info.NonInlinableReason}");
                }
            }
        }

        public void Cleanup()
        {
            _monitoredMethods.Clear();
        }

        public DiagnosticResult GetResults()
        {
            var result = new DiagnosticResult
            {
                DiagnoserName = Name
            };

            foreach (var kvp in _jitInfo)
            {
                var benchmark = kvp.Key;
                var info = kvp.Value;
                var prefix = $"{benchmark}.";
                
                result.Metrics[$"{prefix}IsCompiled"] = info.IsCompiled;
                result.Metrics[$"{prefix}IsInlinable"] = info.IsInlinable;
                result.Metrics[$"{prefix}HasAggressiveInlining"] = info.HasAggressiveInlining;
                result.Metrics[$"{prefix}HasNoInlining"] = info.HasNoInlining;
                result.Metrics[$"{prefix}HasAggressiveOptimization"] = info.HasAggressiveOptimization;
                result.Metrics[$"{prefix}JitOverheadMs"] = info.JitOverhead;
                result.Metrics[$"{prefix}FirstIterationMs"] = info.FirstIterationTime.TotalMilliseconds;
                
                if (info.SubsequentIterationTimes.Count > 0)
                {
                    result.Metrics[$"{prefix}AvgSubsequentMs"] = info.SubsequentIterationTimes.Average(t => t.TotalMilliseconds);
                }

                // Add data points
                result.DataPoints.Add(new DataPoint
                {
                    Timestamp = DateTime.UtcNow,
                    Metric = $"{benchmark}.JitOverhead",
                    Value = info.JitOverhead,
                    Metadata = new Dictionary<string, object>
                    {
                        ["IsInlinable"] = info.IsInlinable,
                        ["NonInlinableReason"] = info.NonInlinableReason
                    }
                });

                // Add warnings
                if (!info.IsCompiled)
                {
                    result.Warnings.Add($"Method {benchmark} was not JIT compiled");
                }

                if (info.JitOverhead > 1.0)
                {
                    result.Warnings.Add($"High JIT overhead detected in {benchmark}: {info.JitOverhead:F2}ms");
                }

                if (!info.IsInlinable && !info.HasNoInlining)
                {
                    result.Warnings.Add($"Method {benchmark} cannot be inlined: {info.NonInlinableReason}");
                }
            }

            return result;
        }

        private void AnalyzeMethodAttributes(MethodInfo method, JitInfo info)
        {
            // Check for MethodImpl attributes
            var methodImpl = method.GetCustomAttribute<MethodImplAttribute>();
            if (methodImpl != null)
            {
                info.HasAggressiveInlining = (methodImpl.Value & MethodImplOptions.AggressiveInlining) != 0;
                info.HasNoInlining = (methodImpl.Value & MethodImplOptions.NoInlining) != 0;
#if NETCOREAPP3_0_OR_GREATER
                info.HasAggressiveOptimization = (methodImpl.Value & MethodImplOptions.AggressiveOptimization) != 0;
#else
                info.HasAggressiveOptimization = false; // Not available in older frameworks
#endif
            }

            // Analyze if method can be inlined
            info.IsInlinable = CanBeInlined(method, out string reason);
            info.NonInlinableReason = reason;
        }

        private bool CanBeInlined(MethodInfo method, out string reason)
        {
            reason = "";

            // Check explicit no-inlining
            var methodImpl = method.GetCustomAttribute<MethodImplAttribute>();
            if (methodImpl != null && (methodImpl.Value & MethodImplOptions.NoInlining) != 0)
            {
                reason = "Marked with NoInlining";
                return false;
            }

            // Check method size (heuristic - methods > 32 bytes of IL typically not inlined)
            var methodBody = method.GetMethodBody();
            if (methodBody != null)
            {
                var ilSize = methodBody.GetILAsByteArray()?.Length ?? 0;
                if (ilSize > 32)
                {
                    reason = $"Method too large ({ilSize} bytes of IL)";
                    return false;
                }

                // Check for exception handling
                if (methodBody.ExceptionHandlingClauses.Count > 0)
                {
                    reason = "Contains exception handling";
                    return false;
                }

                // Check local variables (too many locals prevent inlining)
                if (methodBody.LocalVariables.Count > 8)
                {
                    reason = $"Too many local variables ({methodBody.LocalVariables.Count})";
                    return false;
                }
            }

            // Virtual methods generally not inlined
            if (method.IsVirtual && !method.IsFinal)
            {
                reason = "Virtual method";
                return false;
            }

            // Methods with ref/out parameters might not be inlined
            var parameters = method.GetParameters();
            if (parameters.Any(p => p.ParameterType.IsByRef))
            {
                reason = "Has ref/out parameters";
                return false;
            }

            return true;
        }

        private class JitInfo
        {
            public string BenchmarkName { get; set; } = "";
            public MethodInfo Method { get; set; } = null!;
            public bool IsCompiled { get; set; }
            public bool IsInlinable { get; set; }
            public string NonInlinableReason { get; set; } = "";
            public bool HasAggressiveInlining { get; set; }
            public bool HasNoInlining { get; set; }
            public bool HasAggressiveOptimization { get; set; }
            public long StartJitTime { get; set; }
            public long EndJitTime { get; set; }
            public TimeSpan FirstIterationTime { get; set; }
            public List<TimeSpan> SubsequentIterationTimes { get; } = new();
            public double JitOverhead { get; set; }
        }
    }
}
