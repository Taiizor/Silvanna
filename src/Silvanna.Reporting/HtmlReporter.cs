using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Silvanna.Core.Engine;
using Silvanna.Core.Reporting;

namespace Silvanna.Reporting
{
    /// <summary>
    /// Generates HTML reports for benchmark results.
    /// </summary>
    public class HtmlReporter : IReporter
    {
        private readonly string _outputPath;
        private readonly List<BenchmarkResult> _results = new();
        private DateTime _startTime;

        /// <summary>
        /// Initializes a new instance of the <see cref="HtmlReporter"/> class.
        /// </summary>
        /// <param name="outputPath">The path where the HTML report will be saved.</param>
        public HtmlReporter(string outputPath = "BenchmarkReport.html")
        {
            _outputPath = outputPath;
        }

        /// <inheritdoc/>
        public void ReportStart(List<BenchmarkInfo> benchmarks)
        {
            _startTime = DateTime.Now;
            _results.Clear();
        }

        /// <inheritdoc/>
        public void ReportResult(BenchmarkResult result)
        {
            _results.Add(result);
        }

        /// <inheritdoc/>
        public void ReportSummary(BenchmarkSummary summary)
        {
            var html = GenerateHtml(summary);
            File.WriteAllText(_outputPath, html);
            Console.WriteLine($"HTML report saved to: {Path.GetFullPath(_outputPath)}");
        }

        private string GenerateHtml(BenchmarkSummary summary)
        {
            var sb = new StringBuilder();
            
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang=\"en\">");
            sb.AppendLine("<head>");
            sb.AppendLine("    <meta charset=\"UTF-8\">");
            sb.AppendLine("    <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
            sb.AppendLine("    <title>Silvanna Benchmark Report</title>");
            sb.AppendLine("    <style>");
            sb.AppendLine(GetCss());
            sb.AppendLine("    </style>");
            sb.AppendLine("</head>");
            sb.AppendLine("<body>");
            
            // Header
            sb.AppendLine("    <div class=\"container\">");
            sb.AppendLine("        <h1>Silvanna Benchmark Report</h1>");
            sb.AppendLine($"        <div class=\"info\">Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}</div>");
            
            // Environment Info
            sb.AppendLine("        <div class=\"section\">");
            sb.AppendLine("            <h2>Environment Information</h2>");
            sb.AppendLine("            <table>");
            sb.AppendLine("                <tr><th>Property</th><th>Value</th></tr>");
            sb.AppendLine($"                <tr><td>OS</td><td>{summary.Environment.OS}</td></tr>");
            sb.AppendLine($"                <tr><td>Processor Count</td><td>{summary.Environment.ProcessorCount}</td></tr>");
            sb.AppendLine($"                <tr><td>Runtime</td><td>{summary.Environment.Runtime}</td></tr>");
            sb.AppendLine($"                <tr><td>Machine</td><td>{summary.Environment.MachineName}</td></tr>");
            sb.AppendLine("            </table>");
            sb.AppendLine("        </div>");
            
            // Results by Type
            var groupedResults = summary.Results
                .Where(r => r.IsSuccess)
                .GroupBy(r => r.BenchmarkInfo.Type.Name);
            
            foreach (var group in groupedResults)
            {
                sb.AppendLine($"        <div class=\"section\">");
                sb.AppendLine($"            <h2>{group.Key}</h2>");
                sb.AppendLine("            <table>");
                sb.AppendLine("                <thead>");
                sb.AppendLine("                    <tr>");
                sb.AppendLine("                        <th>Method</th>");
                sb.AppendLine("                        <th>Mean</th>");
                sb.AppendLine("                        <th>Error</th>");
                sb.AppendLine("                        <th>StdDev</th>");
                sb.AppendLine("                        <th>Median</th>");
                sb.AppendLine("                        <th>Ops/Sec</th>");
                
                var hasMemory = group.Any(r => r.MemoryStatistics != null);
                if (hasMemory)
                {
                    sb.AppendLine("                        <th>Allocated</th>");
                    sb.AppendLine("                        <th>Gen0</th>");
                    sb.AppendLine("                        <th>Gen1</th>");
                    sb.AppendLine("                        <th>Gen2</th>");
                }
                
                sb.AppendLine("                    </tr>");
                sb.AppendLine("                </thead>");
                sb.AppendLine("                <tbody>");
                
                foreach (var result in group)
                {
                    sb.AppendLine("                    <tr>");
                    sb.AppendLine($"                        <td>{result.DisplayName}</td>");
                    sb.AppendLine($"                        <td>{FormatTime(result.Statistics.Mean)}</td>");
                    sb.AppendLine($"                        <td>{FormatTime(result.Statistics.StdError)}</td>");
                    sb.AppendLine($"                        <td>{FormatTime(result.Statistics.StdDev)}</td>");
                    sb.AppendLine($"                        <td>{FormatTime(result.Statistics.Median)}</td>");
                    sb.AppendLine($"                        <td>{result.Statistics.OpsPerSecond:N0}</td>");
                    
                    if (hasMemory)
                    {
                        if (result.MemoryStatistics != null)
                        {
                            sb.AppendLine($"                        <td>{FormatBytes(result.MemoryStatistics.BytesAllocatedPerOperation)}</td>");
                            sb.AppendLine($"                        <td>{result.MemoryStatistics.Gen0CollectionsPer1000:F1}</td>");
                            sb.AppendLine($"                        <td>{result.MemoryStatistics.Gen1CollectionsPer1000:F1}</td>");
                            sb.AppendLine($"                        <td>{result.MemoryStatistics.Gen2CollectionsPer1000:F1}</td>");
                        }
                        else
                        {
                            sb.AppendLine("                        <td>-</td><td>-</td><td>-</td><td>-</td>");
                        }
                    }
                    
                    sb.AppendLine("                    </tr>");
                }
                
                sb.AppendLine("                </tbody>");
                sb.AppendLine("            </table>");
                sb.AppendLine("        </div>");
            }
            
            // Errors if any
            var errors = summary.Results.Where(r => !r.IsSuccess).ToList();
            if (errors.Any())
            {
                sb.AppendLine("        <div class=\"section error\">");
                sb.AppendLine("            <h2>Errors</h2>");
                sb.AppendLine("            <ul>");
                foreach (var error in errors)
                {
                    sb.AppendLine($"                <li><strong>{error.DisplayName}:</strong> {error.Error?.Message}</li>");
                }
                sb.AppendLine("            </ul>");
                sb.AppendLine("        </div>");
            }
            
            sb.AppendLine("    </div>");
            sb.AppendLine("</body>");
            sb.AppendLine("</html>");
            
            return sb.ToString();
        }

        private string GetCss()
        {
            return @"
        * {
            margin: 0;
            padding: 0;
            box-sizing: border-box;
        }
        
        body {
            font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif;
            line-height: 1.6;
            color: #333;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            min-height: 100vh;
            padding: 20px;
        }
        
        .container {
            max-width: 1200px;
            margin: 0 auto;
            background: white;
            border-radius: 10px;
            box-shadow: 0 20px 40px rgba(0,0,0,0.1);
            padding: 40px;
        }
        
        h1 {
            color: #764ba2;
            margin-bottom: 10px;
            font-size: 2.5em;
        }
        
        h2 {
            color: #667eea;
            margin: 30px 0 20px;
            font-size: 1.8em;
        }
        
        .info {
            color: #666;
            margin-bottom: 30px;
            font-size: 0.95em;
        }
        
        .section {
            margin: 30px 0;
        }
        
        table {
            width: 100%;
            border-collapse: collapse;
            margin: 20px 0;
        }
        
        th {
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            padding: 12px;
            text-align: left;
            font-weight: 600;
        }
        
        td {
            padding: 10px 12px;
            border-bottom: 1px solid #eee;
        }
        
        tr:hover {
            background-color: #f8f9fa;
        }
        
        .error {
            background-color: #fee;
            border-left: 4px solid #f44;
            padding: 20px;
            border-radius: 5px;
        }
        
        .error h2 {
            color: #d00;
        }
        
        ul {
            margin-left: 20px;
            margin-top: 10px;
        }
        
        @media (max-width: 768px) {
            .container {
                padding: 20px;
            }
            
            h1 {
                font-size: 1.8em;
            }
            
            table {
                font-size: 0.9em;
            }
            
            th, td {
                padding: 8px;
            }
        }
            ";
        }

        private string FormatTime(double nanoseconds)
        {
            if (nanoseconds < 1_000)
                return $"{nanoseconds:F1} ns";
            else if (nanoseconds < 1_000_000)
                return $"{nanoseconds / 1_000:F3} μs";
            else if (nanoseconds < 1_000_000_000)
                return $"{nanoseconds / 1_000_000:F3} ms";
            else
                return $"{nanoseconds / 1_000_000_000:F3} s";
        }

        private string FormatBytes(long bytes)
        {
            if (bytes == 0)
                return "0 B";
            else if (bytes < 1024)
                return $"{bytes} B";
            else if (bytes < 1024 * 1024)
                return $"{bytes / 1024.0:F1} KB";
            else if (bytes < 1024 * 1024 * 1024)
                return $"{bytes / (1024.0 * 1024.0):F1} MB";
            else
                return $"{bytes / (1024.0 * 1024.0 * 1024.0):F1} GB";
        }
    }
}
