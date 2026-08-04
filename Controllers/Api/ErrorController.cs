using AutoCare.Common.Responses;
using AutoCare.Infrastructure;
using AutoCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace AutoCare.Controllers;

// Controller overview:
// Handles error HTTP requests under its configured routes. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. It allows anonymous access where required by application error handling.
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
public class ErrorController : Controller
{
    // Purpose:
    // Handles an unhandled application exception and returns either a structured API error or a user-facing error page.
    //
    // Called by:
    // Other methods in ErrorController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A IActionResult used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    [Route("error")]
    public IActionResult HandleError()
    {
        var exceptionFeature = HttpContext.Features
            .Get<IExceptionHandlerPathFeature>();

        var originalPath = exceptionFeature?.Path;

        // Step: Evaluate the relevant validation or business condition before continuing.
        if (RequestClassification.IsApiRequest(
            HttpContext,
            originalPath
        ))
        {
            return ApiError(
                StatusCodes.Status500InternalServerError,
                "INTERNAL_ERROR",
                "An unexpected error occurred."
            );
        }

        // Step: Set the outgoing HTTP status before rendering the browser-facing error view.
        Response.StatusCode = StatusCodes.Status500InternalServerError;

        // Step: Return the populated view to the browser.
        return View(
            "Error",
            BuildErrorViewModel(
                StatusCodes.Status500InternalServerError,
                "Something went wrong",
                "The request could not be completed. Please try again.",
                originalPath
            )
        );
    }

    // Purpose:
    // Handles a re-executed HTTP status code and returns the appropriate API error or browser error page.
    //
    // Called by:
    // Other methods in ErrorController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - statusCode: The HTTP status code that must be translated into an API response or error page.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A IActionResult used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    [Route("status/{statusCode:int}")]
    public IActionResult StatusCodePage(int statusCode)
    {
        var statusFeature = HttpContext.Features
            .Get<IStatusCodeReExecuteFeature>();

        var originalPath = statusFeature?.OriginalPath;

        var details = GetStatusDetails(statusCode);

        // Step: Evaluate the relevant validation or business condition before continuing.
        if (RequestClassification.IsApiRequest(
            HttpContext,
            originalPath
        ))
        {
            return ApiError(
                statusCode,
                details.Code,
                details.Message
            );
        }

        // Step: Set the outgoing HTTP status before rendering the browser-facing error view.
        Response.StatusCode = statusCode;

        // Step: Return the populated view to the browser.
        return View(
            "StatusCode",
            BuildErrorViewModel(
                statusCode,
                details.Title,
                details.Message,
                originalPath
            )
        );
    }

    // Purpose:
    // Returns the appropriate forbidden response when an authenticated user lacks permission to access a resource.
    //
    // Called by:
    // Other methods in ErrorController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A IActionResult used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    [Route("access-denied")]
    public IActionResult AccessDenied()
    {
        // Step: Evaluate the relevant validation or business condition before continuing.
        if (RequestClassification.IsApiRequest(HttpContext))
        {
            return ApiError(
                StatusCodes.Status403Forbidden,
                "FORBIDDEN",
                "You do not have permission to access this resource."
            );
        }

        // Step: Set the outgoing HTTP status before rendering the browser-facing error view.
        Response.StatusCode = StatusCodes.Status403Forbidden;

        // Step: Return the populated view to the browser.
        return View(
            "AccessDenied",
            BuildErrorViewModel(
                StatusCodes.Status403Forbidden,
                "Access denied",
                "Your account does not have permission to open this page.",
                HttpContext.Request.Path
            )
        );
    }

    // Purpose:
    // Builds a consistent JSON error response for API callers using the supplied status, code, and message.
    //
    // Called by:
    // Other methods in ErrorController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - statusCode: The HTTP status code that must be translated into an API response or error page.
    // - code: A value used to construct the controlled error response shown to the caller.
    // - message: A value used to construct the controlled error response shown to the caller.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A IActionResult used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private IActionResult ApiError(
        int statusCode,
        string code,
        string message
    )
    {
        // Step: Return the completed result object to the caller.
        return new JsonResult(
            new ApiErrorResponse
            {
                Code = code,
                Message = message,
                TraceId = HttpContext.TraceIdentifier
            }
        )
        {
            StatusCode = statusCode
        };
    }

    // Purpose:
    // Builds the view model used by browser-facing error and status pages.
    //
    // Called by:
    // Other methods in ErrorController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - statusCode: The HTTP status code that must be translated into an API response or error page.
    // - title: The title value supplied by model binding or the calling method.
    // - message: A value used to construct the controlled error response shown to the caller.
    // - originalPath: A value used to construct the controlled error response shown to the caller.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A ErrorViewModel used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private ErrorViewModel BuildErrorViewModel(
        int statusCode,
        string title,
        string message,
        string? originalPath
    )
    {
        // Step: Return the completed result object to the caller.
        return new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ??
                        HttpContext.TraceIdentifier,
            StatusCode = statusCode,
            Title = title,
            Message = message,
            OriginalPath = originalPath
        };
    }

    // Purpose:
    // Maps an HTTP status code to the stable error code, title, and user-facing message used by the error controller.
    //
    // Called by:
    // Other methods in ErrorController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - statusCode: The HTTP status code that must be translated into an API response or error page.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A StatusDetails used by the calling controller method.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    // - Submitted data is missing, malformed, or violates a validation rule.
    private static StatusDetails GetStatusDetails(int statusCode)
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return statusCode switch
        {
            StatusCodes.Status400BadRequest => new StatusDetails(
                "BAD_REQUEST",
                "Invalid request",
                "The request could not be processed. Check the submitted information and try again."
            ),

            StatusCodes.Status401Unauthorized => new StatusDetails(
                "UNAUTHORIZED",
                "Sign-in required",
                "Sign in with an authorised account to continue."
            ),

            StatusCodes.Status403Forbidden => new StatusDetails(
                "FORBIDDEN",
                "Access denied",
                "Your account does not have permission to open this page."
            ),

            StatusCodes.Status404NotFound => new StatusDetails(
                "NOT_FOUND",
                "Page not found",
                "The page or resource you requested does not exist, was moved, or is unavailable."
            ),

            _ => new StatusDetails(
                "REQUEST_ERROR",
                "Request could not be completed",
                "The server could not complete this request."
            )
        };
    }

    private sealed record StatusDetails(
        string Code,
        string Title,
        string Message
    );
}
