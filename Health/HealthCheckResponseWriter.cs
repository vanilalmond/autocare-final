using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AutoCare.Health;

// Type overview:
// Writes health-check results as a compact JSON document suitable for load balancers, dashboards, and diagnostics.
public static class HealthCheckResponseWriter
{
    // Purpose:
    // Serializes the aggregated ASP.NET Core health report into the JSON schema expected by operations tooling.
    //
    // Process:
    // Sets the response type, projects overall status plus individual entries and durations, and writes JSON asynchronously.
    //
    // Returns:
    // Completes after the response body is written.
    public static async Task WriteAsync(
        HttpContext context,
        HealthReport report
    )
    {
        context.Response.ContentType = "application/json";

        var response = new
        {
            status = report.Status.ToString(),
            checkedAt = DateTimeOffset.UtcNow,
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                description = entry.Value.Description
            })
        };

        await context.Response.WriteAsJsonAsync(response);
    }
}
