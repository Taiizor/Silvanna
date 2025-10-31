using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Silvanna.Core.Engine;

namespace Silvanna.Cloud
{
    /// <summary>
    /// Provides real-time monitoring capabilities through WebSocket connection to cloud dashboard.
    /// </summary>
    public class RealTimeMonitor : IDisposable
    {
        private ClientWebSocket? _webSocket;
        private CancellationTokenSource? _cancellationTokenSource;
        private readonly CloudDashboardConfig _config;
        private readonly JsonSerializerOptions _jsonOptions;
        private bool _isConnected;
        private readonly Queue<BenchmarkResult> _resultQueue;
        private readonly SemaphoreSlim _sendSemaphore;

        /// <summary>
        /// Occurs when connected to the dashboard.
        /// </summary>
        public event EventHandler? Connected;

        /// <summary>
        /// Occurs when disconnected from the dashboard.
        /// </summary>
        public event EventHandler? Disconnected;

        /// <summary>
        /// Occurs when a message is received from the dashboard.
        /// </summary>
        public event EventHandler<DashboardMessage>? MessageReceived;

        /// <summary>
        /// Initializes a new instance of the <see cref="RealTimeMonitor"/> class.
        /// </summary>
        public RealTimeMonitor(CloudDashboardConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _resultQueue = new Queue<BenchmarkResult>();
            _sendSemaphore = new SemaphoreSlim(1, 1);
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
        }

        /// <summary>
        /// Connects to the real-time monitoring dashboard.
        /// </summary>
        public async Task ConnectAsync()
        {
            if (_isConnected)
                return;

            try
            {
                _webSocket = new ClientWebSocket();
                _cancellationTokenSource = new CancellationTokenSource();
                
                // Add authentication header if API key is provided
                if (!string.IsNullOrEmpty(_config.ApiKey))
                {
                    _webSocket.Options.SetRequestHeader("X-API-Key", _config.ApiKey);
                }

                // Convert HTTP endpoint to WebSocket endpoint
                var wsEndpoint = _config.ApiEndpoint
                    .Replace("https://", "wss://")
                    .Replace("http://", "ws://");
                
                var wsUri = new Uri($"{wsEndpoint}/ws/monitor");
                
                await _webSocket.ConnectAsync(wsUri, _cancellationTokenSource.Token);
                _isConnected = true;

                // Send initial authentication/project info
                await SendMessageAsync(new
                {
                    type = "auth",
                    projectId = _config.ProjectId,
                    metadata = _config.Metadata
                });

                Connected?.Invoke(this, EventArgs.Empty);
                
                // Start receiving messages
                _ = Task.Run(ReceiveLoop, _cancellationTokenSource.Token);
                
                Console.WriteLine($"🌐 Connected to real-time dashboard: {wsUri}");
            }
            catch (Exception ex)
            {
                throw new CloudDashboardException($"Failed to connect to real-time monitor: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Sends benchmark result in real-time.
        /// </summary>
        public async Task SendResultAsync(BenchmarkResult result)
        {
            if (!_isConnected || _webSocket?.State != WebSocketState.Open)
            {
                _resultQueue.Enqueue(result);
                return;
            }

            await _sendSemaphore.WaitAsync();
            try
            {
                var message = new
                {
                    type = "result",
                    timestamp = DateTime.UtcNow,
                    benchmarkName = result.DisplayName,
                    mean = result.Statistics.Mean,
                    median = result.Statistics.Median,
                    stdDev = result.Statistics.StdDev,
                    opsPerSecond = result.Statistics.OpsPerSecond,
                    memoryAllocated = result.MemoryStatistics?.BytesAllocatedPerOperation ?? 0,
                    isSuccess = result.IsSuccess,
                    error = result.Error?.Message
                };

                await SendMessageAsync(message);
                
                // Process queued results
                while (_resultQueue.Count > 0 && _isConnected)
                {
                    var queuedResult = _resultQueue.Dequeue();
                    await SendResultAsync(queuedResult);
                }
            }
            finally
            {
                _sendSemaphore.Release();
            }
        }

        /// <summary>
        /// Sends a custom metric to the dashboard.
        /// </summary>
        public async Task SendMetricAsync(string name, double value, Dictionary<string, object>? tags = null)
        {
            if (!_isConnected)
                return;

            await SendMessageAsync(new
            {
                type = "metric",
                name,
                value,
                timestamp = DateTime.UtcNow,
                tags = tags ?? new Dictionary<string, object>()
            });
        }

        /// <summary>
        /// Requests live comparison with another run.
        /// </summary>
        public async Task RequestLiveComparisonAsync(string baselineRunId)
        {
            if (!_isConnected)
                return;

            await SendMessageAsync(new
            {
                type = "compare",
                baselineRunId,
                currentRunId = Guid.NewGuid().ToString()
            });
        }

        private async Task SendMessageAsync(object message)
        {
            if (_webSocket?.State != WebSocketState.Open)
                return;

            var json = JsonSerializer.Serialize(message, _jsonOptions);
            var bytes = Encoding.UTF8.GetBytes(json);
            var buffer = new ArraySegment<byte>(bytes);
            
            await _webSocket.SendAsync(buffer, WebSocketMessageType.Text, true, CancellationToken.None);
        }

        private async Task ReceiveLoop()
        {
            var buffer = new ArraySegment<byte>(new byte[4096]);
            var messageBuilder = new StringBuilder();

            while (_webSocket?.State == WebSocketState.Open && !_cancellationTokenSource!.Token.IsCancellationRequested)
            {
                try
                {
                    WebSocketReceiveResult result;
                    messageBuilder.Clear();

                    do
                    {
                        result = await _webSocket.ReceiveAsync(buffer, _cancellationTokenSource.Token);
                        
                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            await DisconnectAsync();
                            return;
                        }

                        if (result.MessageType == WebSocketMessageType.Text)
                        {
                            var text = Encoding.UTF8.GetString(buffer.Array!, buffer.Offset, result.Count);
                            messageBuilder.Append(text);
                        }
                    } while (!result.EndOfMessage);

                    if (messageBuilder.Length > 0)
                    {
                        ProcessMessage(messageBuilder.ToString());
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ WebSocket receive error: {ex.Message}");
                    await DisconnectAsync();
                    break;
                }
            }
        }

        private void ProcessMessage(string json)
        {
            try
            {
                var message = JsonSerializer.Deserialize<DashboardMessage>(json, _jsonOptions);
                if (message != null)
                {
                    MessageReceived?.Invoke(this, message);
                    
                    // Handle specific message types
                    switch (message.Type?.ToLower())
                    {
                        case "alert":
                            Console.WriteLine($"⚠️ Dashboard Alert: {message.Data}");
                            break;
                        case "comparison":
                            Console.WriteLine($"📊 Live comparison available: {message.Data}");
                            break;
                        case "suggestion":
                            Console.WriteLine($"💡 Performance suggestion: {message.Data}");
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to process dashboard message: {ex.Message}");
            }
        }

        /// <summary>
        /// Disconnects from the real-time monitor.
        /// </summary>
        public async Task DisconnectAsync()
        {
            if (!_isConnected)
                return;

            _isConnected = false;
            _cancellationTokenSource?.Cancel();

            if (_webSocket?.State == WebSocketState.Open)
            {
                await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, 
                    "Closing connection", CancellationToken.None);
            }

            _webSocket?.Dispose();
            _webSocket = null;
            
            Disconnected?.Invoke(this, EventArgs.Empty);
            Console.WriteLine("🔌 Disconnected from real-time dashboard");
        }

        public void Dispose()
        {
            DisconnectAsync().GetAwaiter().GetResult();
            _cancellationTokenSource?.Dispose();
            _sendSemaphore?.Dispose();
        }
    }

    /// <summary>
    /// Message received from the dashboard.
    /// </summary>
    public class DashboardMessage
    {
        public string? Type { get; set; }
        public object? Data { get; set; }
        public DateTime Timestamp { get; set; }
        public Dictionary<string, object>? Metadata { get; set; }
    }

    /// <summary>
    /// Live performance insights from the dashboard.
    /// </summary>
    public class LiveInsights
    {
        public string BenchmarkName { get; set; } = "";
        public double CurrentPerformance { get; set; }
        public double ExpectedPerformance { get; set; }
        public double Deviation { get; set; }
        public string Severity { get; set; } = "";
        public List<string> Recommendations { get; set; } = new();
    }

    /// <summary>
    /// Real-time alert from the dashboard.
    /// </summary>
    public class RealTimeAlert
    {
        public string AlertId { get; set; } = "";
        public AlertType Type { get; set; }
        public string BenchmarkName { get; set; } = "";
        public double Threshold { get; set; }
        public double ActualValue { get; set; }
        public string Message { get; set; } = "";
        public DateTime Timestamp { get; set; }
    }
}
