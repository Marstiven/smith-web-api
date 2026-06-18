using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Serilog.Context;
using System.IO;
using System.Text;

namespace InventoryAPI.Middleware
{
    public class RequestResponseLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestResponseLoggingMiddleware> _logger;
        private const int MaxBodyLength = 1024;
        private static readonly HashSet<string> SensitiveHeaders = new(StringComparer.OrdinalIgnoreCase)
        {
            "Authorization", "Cookie", "Set-Cookie", "X-Access-Token"
        };
        private static readonly HashSet<string> SkipPaths = new(StringComparer.OrdinalIgnoreCase)
        {
            "/health", "/health/ready", "/health/live", "/swagger", "/favicon.ico"
        };

        public RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (ShouldSkip(context.Request.Path))
            {
                await _next(context);
                return;
            }

            var correlationId = context.Response.Headers["X-Correlation-ID"].FirstOrDefault() ?? "unknown";
            var request = context.Request;

            request.EnableBuffering();

            var requestBody = await ReadBodyAsync(request.Body);
            request.Body.Position = 0;

            var originalBodyStream = context.Response.Body;
            using var responseBodyStream = new MemoryStream();
            context.Response.Body = responseBodyStream;

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                await _next(context);
            }
            finally
            {
                stopwatch.Stop();

                context.Response.Body.Seek(0, SeekOrigin.Begin);
                var responseBody = await new StreamReader(context.Response.Body).ReadToEndAsync();
                context.Response.Body.Seek(0, SeekOrigin.Begin);

                await responseBodyStream.CopyToAsync(originalBodyStream);
                context.Response.Body = originalBodyStream;

                var statusCode = context.Response.StatusCode;
                var logLevel = statusCode >= 400 ? LogLevel.Warning : LogLevel.Information;

                _logger.Log(logLevel,
                    "HTTP {Method} {Path} {QueryString} => {StatusCode} in {ElapsedMs}ms | CorrelationId: {CorrelationId} | Request: {RequestBody} | Response: {ResponseBody}",
                    request.Method,
                    request.Path,
                    request.QueryString,
                    statusCode,
                    stopwatch.ElapsedMilliseconds,
                    correlationId,
                    Truncate(requestBody),
                    statusCode >= 400 ? Truncate(responseBody) : "[omitted]");
            }
        }

        private static bool ShouldSkip(PathString path)
        {
            return SkipPaths.Any(p => path.StartsWithSegments(p));
        }

        private static async Task<string> ReadBodyAsync(Stream stream)
        {
            stream.Position = 0;
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
            var text = await reader.ReadToEndAsync();
            stream.Position = 0;
            return text;
        }

        private static string Truncate(string input)
        {
            if (string.IsNullOrEmpty(input)) return "[empty]";
            if (input.Length <= MaxBodyLength) return input;
            return input.Substring(0, MaxBodyLength) + $"... [truncated {input.Length} chars]";
        }
    }
}
