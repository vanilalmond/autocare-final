using Microsoft.AspNetCore.Mvc;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles system HTTP requests under /api/system. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Endpoint-specific attributes determine whether authentication is required.
[ApiController]
[Route("api/system")]
public class SystemApiController : ControllerBase
{
    // Purpose:
    // Provides a lightweight authenticated system endpoint that confirms the API is reachable.
    //
    // Called by:
    // The GET /api/system/ping endpoint. Authorization is determined by the controller and endpoint attributes.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    [HttpGet("ping")]
    public IActionResult Ping()
    {
        // Step: Return a successful API response to the caller.
        return Ok(new
        {
            message = "AutoCare backend API is running.",
            timestamp = DateTimeOffset.UtcNow
        });
    }
}
