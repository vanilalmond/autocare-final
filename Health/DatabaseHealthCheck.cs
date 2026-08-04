using AutoCare.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AutoCare.Health;

// Type overview:
// Health-check component that opens a scoped database context and verifies that PostgreSQL can answer a lightweight query.
public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DatabaseHealthCheck> _logger;

    // Purpose:
    // Initializes DatabaseHealthCheck and stores the scope factory used to resolve a fresh DbContext and the diagnostics logger.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready DatabaseHealthCheck instance created by dependency injection.
    public DatabaseHealthCheck(
        IServiceScopeFactory scopeFactory,
        ILogger<DatabaseHealthCheck> logger
    )
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    // Purpose:
    // Checks whether the application can reach and query the configured database.
    //
    // Process:
    // Creates a dependency-injection scope, resolves ApplicationDbContext, calls CanConnectAsync with cancellation, records degraded diagnostics through logging, and converts exceptions into an unhealthy result.
    //
    // Returns:
    // Returns Healthy when PostgreSQL responds or Unhealthy with a safe description when it does not.
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // Step: Await the dependent operation before deciding the next workflow state.
            var canConnect = await dbContext.Database
                .CanConnectAsync(cancellationToken);

            if (canConnect)
            {
                // Step: Return the health state in the standard ASP.NET Core health-check format.
                return HealthCheckResult.Healthy(
                    "PostgreSQL database connection is available."
                );
            }

            // Step: Return the health state in the standard ASP.NET Core health-check format.
            return HealthCheckResult.Unhealthy(
                "PostgreSQL database connection is unavailable."
            );
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Database readiness health check failed."
            );

            // Step: Return the health state in the standard ASP.NET Core health-check format.
            return HealthCheckResult.Unhealthy(
                "PostgreSQL database readiness check failed."
            );
        }
    }
}
