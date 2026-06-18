using InventoryAPI.Data;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Text.Json;

namespace InventoryAPI.Extensions
{
    public static class HealthCheckExtensions
    {
        public static void AddCustomHealthChecks(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");

            services.AddHealthChecks()
                .AddSqlServer(
                    connectionString!,
                    name: "sqlserver",
                    failureStatus: HealthStatus.Unhealthy,
                    tags: new[] { "ready", "db" })
                .AddCheck<MigrationHealthCheck>(
                    "migrations",
                    failureStatus: HealthStatus.Unhealthy,
                    tags: new[] { "ready" })
                .AddCheck<MemoryHealthCheck>(
                    "memory",
                    tags: new[] { "live" })
                .AddCheck<DiskHealthCheck>(
                    "disk",
                    tags: new[] { "live" });
        }

        public static void MapCustomHealthChecks(this WebApplication app)
        {
            app.MapHealthChecks("/health", new HealthCheckOptions
            {
                Predicate = _ => true,
                ResponseWriter = WriteHealthCheckResponse
            });

            app.MapHealthChecks("/health/ready", new HealthCheckOptions
            {
                Predicate = r => r.Tags.Contains("ready"),
                ResponseWriter = WriteHealthCheckResponse
            });

            app.MapHealthChecks("/health/live", new HealthCheckOptions
            {
                Predicate = r => r.Tags.Contains("live"),
                ResponseWriter = WriteHealthCheckResponse
            });
        }

        private static async Task WriteHealthCheckResponse(HttpContext context, HealthReport report)
        {
            context.Response.ContentType = "application/json; charset=utf-8";

            var response = new
            {
                status = report.Status.ToString(),
                checks = report.Entries.Select(e => new
                {
                    name = e.Key,
                    status = e.Value.Status.ToString(),
                    description = e.Value.Description,
                    duration = e.Value.Duration.TotalMilliseconds,
                    data = e.Value.Data
                }),
                totalDuration = report.TotalDuration.TotalMilliseconds
            };

            var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            });

            await context.Response.WriteAsync(json);
        }
    }

    public class MigrationHealthCheck : IHealthCheck
    {
        private readonly ApplicationDBContext _context;
        private readonly ILogger<MigrationHealthCheck> _logger;

        public MigrationHealthCheck(ApplicationDBContext context, ILogger<MigrationHealthCheck> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                var pendingMigrations = await _context.Database.GetPendingMigrationsAsync(cancellationToken);
                var pendingCount = pendingMigrations.Count();

                if (pendingCount > 0)
                {
                    _logger.LogWarning("Pending migrations: {Count} - {Migrations}", pendingCount, string.Join(", ", pendingMigrations));
                    return HealthCheckResult.Degraded($"Hay {pendingCount} migraciones pendientes");
                }

                return HealthCheckResult.Healthy("Base de datos actualizada");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verificando migraciones");
                return HealthCheckResult.Unhealthy("Error al verificar migraciones", ex);
            }
        }
    }

    public class MemoryHealthCheck : IHealthCheck
    {
        private const long MaxMemoryBytes = 1024 * 1024 * 1024; // 1GB

        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            var allocated = GC.GetTotalMemory(forceFullCollection: false);
            var status = allocated < MaxMemoryBytes ? HealthStatus.Healthy : HealthStatus.Degraded;
            return Task.FromResult(new HealthCheckResult(status, $"Memoria asignada: {allocated / 1024 / 1024} MB"));
        }
    }

    public class DiskHealthCheck : IHealthCheck
    {
        private const long MinFreeBytes = 500 * 1024 * 1024; // 500MB

        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                var drive = new System.IO.DriveInfo(AppContext.BaseDirectory);
                var freeSpace = drive.AvailableFreeSpace;
                var status = freeSpace > MinFreeBytes ? HealthStatus.Healthy : HealthStatus.Degraded;
                return Task.FromResult(new HealthCheckResult(status, $"Espacio libre en disco: {freeSpace / 1024 / 1024} MB"));
            }
            catch (Exception ex)
            {
                return Task.FromResult(HealthCheckResult.Unhealthy("Error verificando disco", ex));
            }
        }
    }
}
