using AutoCare.Common.Responses;
using Microsoft.AspNetCore.Diagnostics;

namespace AutoCare.Common.Exceptions;

// Type overview:
// Application-wide exception handler that logs unexpected failures and returns a safe API or HTML response without exposing internals.
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    // Purpose:
    // Initializes GlobalExceptionHandler and stores the structured logger used for unhandled failures.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready GlobalExceptionHandler instance created by dependency injection.
    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger
    )
    {
        _logger = logger;
    }

    // Purpose:
    // Handles an unhandled exception at the application boundary and chooses an API or HTML response.
    //
    // Process:
    // Logs the exception with trace context, avoids rewriting a started response, clears the response, classifies the request, then emits a generic JSON problem or redirects/renders the error path without leaking exception details.
    //
    // Returns:
    // Returns true when the exception response was handled.
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        if (httpContext.Response.HasStarted)
        {
            return false;
        }

        _logger.LogError(
            exception,
            "Unhandled exception occurred. TraceId: {TraceId}",
            httpContext.TraceIdentifier
        );

        var response = new ApiErrorResponse
        {
            Code = "INTERNAL_ERROR",
            Message = "An unexpected error occurred.",
            TraceId = httpContext.TraceIdentifier
        };

        httpContext.Response.StatusCode =
            StatusCodes.Status500InternalServerError;

        httpContext.Response.ContentType = "application/json";

        await httpContext.Response.WriteAsJsonAsync(
            response,
            cancellationToken
        );

        return true;
    }
}
