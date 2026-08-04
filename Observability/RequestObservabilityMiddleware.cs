using AutoCare.Configuration;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace AutoCare.Observability;

// Logs only operational metadata. It deliberately excludes request bodies,
// Authorization headers, query strings, passwords, and personal profile data.
// Type overview:
// ASP.NET Core middleware that measures requests, returns a trace ID header, and writes structured completion logs.
public sealed class RequestObservabilityMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestObservabilityMiddleware> _logger;
    private readonly IOptions<ObservabilityOptions> _options;

    // Purpose:
    // Initializes RequestObservabilityMiddleware and stores the next request delegate, logger, and observability options.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready RequestObservabilityMiddleware instance created by dependency injection.
    public RequestObservabilityMiddleware(
        RequestDelegate next,
        ILogger<RequestObservabilityMiddleware> logger,
        IOptions<ObservabilityOptions> options
    )
    {
        _next = next;
        _logger = logger;
        _options = options;
    }

    // Purpose:
    // Measures one HTTP request, exposes its trace identifier, and records structured completion telemetry.
    //
    // Process:
    // Starts a timer, derives the distributed/request trace ID, adds X-Trace-Id before response headers are sent, invokes downstream middleware, and in a finally block records metrics and logs unless the path is excluded.
    //
    // Returns:
    // Completes when downstream processing and observability recording finish; downstream exceptions continue propagating.
    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestPath = context.Request.Path.Value ?? "/";
        var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;

        context.Response.OnStarting(() =>
        {
            if (!context.Response.Headers.ContainsKey("X-Trace-Id"))
            {
                context.Response.Headers.Append("X-Trace-Id", traceId);
            }

            return Task.CompletedTask;
        });

        try
        {
            // Step: Pass control to the next middleware and selected endpoint in the ASP.NET Core request pipeline.
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();

            if (ShouldLogRequest(requestPath))
            {
                var statusCode = context.Response.StatusCode;
                var route = context.GetEndpoint()?.DisplayName ?? requestPath;

                AutoCareTelemetry.RecordHttpRequest(
                    context.Request.Method,
                    route,
                    statusCode,
                    stopwatch.Elapsed.TotalMilliseconds
                );

                using (_logger.BeginScope(new Dictionary<string, object?>
                {
                    ["TraceId"] = traceId,
                    ["HttpMethod"] = context.Request.Method,
                    ["RequestPath"] = requestPath,
                    ["StatusCode"] = statusCode
                }))
                {
                    _logger.LogInformation(
                        "HTTP request completed. Method: {HttpMethod}; Path: {RequestPath}; StatusCode: {StatusCode}; ElapsedMilliseconds: {ElapsedMilliseconds}",
                        context.Request.Method,
                        requestPath,
                        statusCode,
                        Math.Round(stopwatch.Elapsed.TotalMilliseconds, 2)
                    );
                }
            }
        }
    }

    // Purpose:
    // Determines whether the current path should be included in request completion logs.
    //
    // Process:
    // Honors the observability option for health checks and otherwise excludes /health paths to reduce monitoring noise.
    //
    // Returns:
    // Returns true when logging should occur.
    private bool ShouldLogRequest(string requestPath)
    {
        return _options.Value.LogHealthCheckRequests ||
               !requestPath.StartsWith("/health", StringComparison.OrdinalIgnoreCase);
    }
}
