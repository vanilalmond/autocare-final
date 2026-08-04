using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.MaintenanceReminders;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoCare.Controllers.Api;

// Controller responsibility:
// Provides an administrator-only maintenance endpoint that manually runs the
// due-reminder processor. It is intended for controlled operational use or
// testing when administrators need to process reminders immediately instead of
// waiting for the scheduled background workflow.
//
// Security and design notes:
// - Every endpoint requires a JWT containing the Admin role.
// - Business rules remain in services or explicit workflow code; the controller
//   owns HTTP binding, response mapping, and safe error translation.
[ApiController]
[Route("api/admin/maintenance-reminders")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Admin
)]
public class AdminMaintenanceRemindersApiController : ControllerBase
{
    private readonly IMaintenanceReminderProcessor _reminderProcessor;

    // Purpose:
    // Initializes AdminMaintenanceRemindersApiController and stores the
    // dependencies required by its API request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when the controller is instantiated for an
    // incoming request.
    //
    // Inputs:
    // - reminderProcessor (IMaintenanceReminderProcessor): Injected application
    // service that owns the related business workflow and data access.
    //
    // Process:
    // 1. Stores each injected dependency in a private read-only field so all
    // request handlers use the configured application services or database
    // context.
    // 2. Performs no business operation or database query during construction.
    //
    // Returns:
    // - No return value; ASP.NET Core receives the initialized controller
    // instance.
    public AdminMaintenanceRemindersApiController(
        IMaintenanceReminderProcessor reminderProcessor
    )
    {
        // Store `reminderProcessor` in `_reminderProcessor` so later request handlers can reuse the injected dependency.
        _reminderProcessor = reminderProcessor;
    }

    // Purpose:
    // Runs the maintenance-reminder processor immediately and returns the number
    // of reminders processed during this execution.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/admin/maintenance-reminders/process-due
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - cancellationToken (CancellationToken): Cancellation signal used to stop
    // processing if the request is aborted.
    //
    // Process:
    // 1. Delegates the process due reminders business operation to
    // `_reminderProcessor.ProcessDueRemindersAsync`, which owns the related domain
    // validation and persistence rules.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    [HttpPost("process-due")]
    public async Task<
        ActionResult<ApiResponse<ProcessMaintenanceRemindersResponse>>
    > ProcessDueReminders(CancellationToken cancellationToken)
    {
        // Delegate the process due reminders workflow to `_reminderProcessor.ProcessDueRemindersAsync`, where the related business rules are enforced.
        var result = await _reminderProcessor.ProcessDueRemindersAsync(
            cancellationToken
        );

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<ProcessMaintenanceRemindersResponse>.SuccessResponse(
                result,
                "Maintenance reminders processed successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }
}
