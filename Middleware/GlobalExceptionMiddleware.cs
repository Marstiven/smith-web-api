using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Serilog.Context;
using System.Net;
using System.Text.Json;

namespace InventoryAPI.Middleware
{
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;

        public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            var correlationId = context.Response.Headers["X-Correlation-ID"].FirstOrDefault() ?? "unknown";

            using (LogContext.PushProperty("CorrelationId", correlationId))
            {
                var (statusCode, title, detail) = MapException(exception);

                _logger.LogError(exception,
                    "Unhandled exception: {ExceptionType} - {Message} | CorrelationId: {CorrelationId} | Path: {Path} | Method: {Method}",
                    exception.GetType().Name,
                    exception.Message,
                    correlationId,
                    context.Request.Path,
                    context.Request.Method);

                context.Response.ContentType = "application/problem+json";
                context.Response.StatusCode = statusCode;

                var problemDetails = new ProblemDetails
                {
                    Status = statusCode,
                    Title = title,
                    Detail = detail,
                    Instance = context.Request.Path,
                    Type = $"https://httpstatuses.com/{statusCode}"
                };

                problemDetails.Extensions["traceId"] = correlationId;
                problemDetails.Extensions["timestamp"] = DateTimeOffset.UtcNow.ToString("O");

                var json = JsonSerializer.Serialize(problemDetails, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                await context.Response.WriteAsync(json);
            }
        }

        private static (int statusCode, string title, string detail) MapException(Exception exception)
        {
            return exception switch
            {
                ArgumentException or ArgumentNullException => (StatusCodes.Status400BadRequest, "Bad Request", exception.Message),
                InvalidOperationException => (StatusCodes.Status400BadRequest, "Invalid Operation", exception.Message),
                KeyNotFoundException => (StatusCodes.Status404NotFound, "Not Found", exception.Message),
                UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized", "No autorizado"),
                Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Conflict", "El recurso fue modificado por otro usuario. Recargue e intente nuevamente."),
                Microsoft.EntityFrameworkCore.DbUpdateException => (StatusCodes.Status400BadRequest, "Database Error", "Error al guardar los cambios. Verifique los datos e intente nuevamente."),
                _ => (StatusCodes.Status500InternalServerError, "Internal Server Error", "Ocurrió un error inesperado. Por favor, intente más tarde.")
            };
        }
    }
}
