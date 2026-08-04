using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.Common.Time;
using AutoCare.Data;
using AutoCare.DTOs.MaintenanceReminders;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles maintenance reminders HTTP requests under /api. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Access is restricted by the controller authorization policy (AppRoles.Customer).
[ApiController]
[Route("api")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Customer
)]
public class MaintenanceRemindersApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    // Purpose:
    // Initializes MaintenanceRemindersApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates MaintenanceRemindersApiController.
    //
    // Inputs:
    // - context: The Entity Framework database context used for AutoCare persistence and queries.
    //
    // Process:
    // 1. Stores the dependencies supplied by ASP.NET Core dependency injection so later request handlers can reuse them.
    //
    // Returns:
    // - A fully initialized controller instance ready to process requests.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    public MaintenanceRemindersApiController(
        ApplicationDbContext context
    )
    {
        // Step: Retain the context dependency so later controller operations can use it through dependency injection.
        _context = context;
    }

    // Purpose:
    // Retrieves maintenance reminders belonging to the currently authenticated user while enforcing account-level data isolation.
    //
    // Called by:
    // The GET /api/maintenance-reminders endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - dueOnly: The due only value supplied by model binding or the calling method.
    // - status: The status value supplied by model binding or the calling method.
    // - pageNumber: A pagination value controlling which records are returned.
    // - pageSize: A pagination value controlling which records are returned.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    // 4. Maps internal entities or service results into DTOs defined by the public API contract.
    // 5. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    [HttpGet("maintenance-reminders")]
    public async Task<
        ActionResult<ApiResponse<PagedResult<MaintenanceReminderResponse>>>
    > GetMyMaintenanceReminders(
        [FromQuery] bool dueOnly = false,
        [FromQuery] MaintenanceReminderStatus? status = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Normalize and constrain the supplied values before using them.
        pageNumber = Math.Max(pageNumber, 1);
        // Step: Normalize and constrain the supplied values before using them.
        pageSize = Math.Clamp(pageSize, 1, 50);

        var now = DateTimeOffset.UtcNow;

        var query = GetCustomerReminderQuery(customerUserId);

        // Step: Apply the optional value or filter only when it was supplied.
        if (status.HasValue)
        {
            // Step: Apply the supplied optional filters to the database query.
            query = query.Where(reminder =>
                reminder.Status == status.Value
            );
        }

        // Step: Evaluate the relevant validation or business condition before continuing.
        if (dueOnly)
        {
            // Step: Apply the supplied optional filters to the database query.
            query = query.Where(reminder =>
                reminder.Status == MaintenanceReminderStatus.Active &&
                (
                    (reminder.DueDate.HasValue &&
                     reminder.DueDate.Value <= now)
                    ||
                    (reminder.DueMileage.HasValue &&
                     reminder.Vehicle.MileageKm.HasValue &&
                     reminder.Vehicle.MileageKm.Value >=
                        reminder.DueMileage.Value)
                )
            );
        }

        // Step: Count the matching records for pagination or summary information.
        var totalCount = await query.CountAsync();

        var reminders = await query
            .OrderBy(reminder => reminder.Status !=
                MaintenanceReminderStatus.Active)
            .ThenBy(reminder => reminder.DueDate ?? DateTimeOffset.MaxValue)
            .ThenBy(reminder => reminder.DueMileage ?? int.MaxValue)
            .ThenByDescending(reminder => reminder.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Step: Create the new object using the validated data required by this operation.
        var result = new PagedResult<MaintenanceReminderResponse>
        {
            Items = reminders
                .Select(reminder => ToResponse(reminder, now))
                .ToList(),

            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<
                PagedResult<MaintenanceReminderResponse>
            >.SuccessResponse(
                result,
                "Maintenance reminders retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves maintenance reminder required by the current workflow and returns a controlled result when the requested data is unavailable.
    //
    // Called by:
    // The GET /api/maintenance-reminders/{reminderId:guid} endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - reminderId: The unique identifier used to locate or scope the relevant reminder record.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    // 4. Maps internal entities or service results into DTOs defined by the public API contract.
    // 5. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpGet("maintenance-reminders/{reminderId:guid}")]
    public async Task<
        ActionResult<ApiResponse<MaintenanceReminderResponse>>
    > GetMaintenanceReminder(Guid reminderId)
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Load the requested record and allow a missing result to be handled safely.
        var reminder = await GetCustomerReminderQuery(customerUserId)
            .FirstOrDefaultAsync(existingReminder =>
                existingReminder.MaintenanceReminderId == reminderId
            );

        // Step: Stop when the required record or value could not be found.
        if (reminder is null)
        {
            return ReminderNotFoundResponse();
        }

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<MaintenanceReminderResponse>.SuccessResponse(
                ToResponse(reminder, DateTimeOffset.UtcNow),
                "Maintenance reminder retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Creates maintenance reminder after validating the request, authenticated user, ownership rules, and applicable business constraints.
    //
    // Called by:
    // The POST /api/vehicles/{vehicleId:guid}/maintenance-reminders endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - vehicleId: The unique identifier used to locate or scope the relevant vehicle record.
    // - request: The request DTO containing the values submitted by the API caller.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    // 4. Persists the validated state changes to the database.
    // 5. Maps internal entities or service results into DTOs defined by the public API contract.
    // 6. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 400 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    // - Submitted data is missing, malformed, or violates a validation rule.
    [HttpPost("vehicles/{vehicleId:guid}/maintenance-reminders")]
    public async Task<
        ActionResult<ApiResponse<MaintenanceReminderResponse>>
    > CreateMaintenanceReminder(
        Guid vehicleId,
        [FromBody] CreateMaintenanceReminderRequest request
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        var dueDate = request.DueDate.HasValue
            ? AutoCareTime.NormalizeAutoCareDate(request.DueDate.Value)
            : (DateTimeOffset?)null;

        // Step: Apply the optional value or filter only when it was supplied.
        if (!dueDate.HasValue && !request.DueMileage.HasValue)
        {
            return BadRequest(new ApiErrorResponse
            {
                Code = "REMINDER_DUE_TARGET_REQUIRED",
                Message = "Provide a due date, due mileage, or both.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Step: Apply the optional value or filter only when it was supplied.
        if (dueDate.HasValue &&
            dueDate.Value <= DateTimeOffset.UtcNow)
        {
            return BadRequest(new ApiErrorResponse
            {
                Code = "INVALID_DUE_DATE",
                Message = "The due date must be in the future.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Step: Load the requested record and allow a missing result to be handled safely.
        var vehicle = await _context.Vehicles
            .FirstOrDefaultAsync(existingVehicle =>
                existingVehicle.VehicleId == vehicleId &&
                existingVehicle.OwnerUserId == customerUserId &&
                existingVehicle.IsActive
            );

        // Step: Stop when the required record or value could not be found.
        if (vehicle is null)
        {
            return VehicleNotFoundResponse();
        }

        // Step: Apply the optional value or filter only when it was supplied.
        if (request.DueMileage.HasValue &&
            vehicle.MileageKm.HasValue &&
            request.DueMileage.Value <= vehicle.MileageKm.Value)
        {
            return BadRequest(new ApiErrorResponse
            {
                Code = "INVALID_DUE_MILEAGE",
                Message = "Due mileage must be greater than the vehicle's current mileage.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Step: Apply the optional value or filter only when it was supplied.
        if (request.RelatedBookingId.HasValue)
        {
            // Step: Check the database for an existing record that could conflict with this operation.
            var relatedBookingExists = await _context.ServiceBookings
                .AsNoTracking()
                .AnyAsync(booking =>
                    booking.BookingId == request.RelatedBookingId.Value &&
                    booking.VehicleId == vehicleId &&
                    booking.CustomerUserId == customerUserId &&
                    booking.Status == BookingStatus.Completed
                );

            // Step: Prevent duplicate or conflicting records before making changes.
            if (!relatedBookingExists)
            {
                return BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_RELATED_BOOKING",
                    Message = "The related booking must be a completed service for this vehicle.",
                    TraceId = HttpContext.TraceIdentifier
                });
            }
        }

        // Step: Create the new object using the validated data required by this operation.
        var reminder = new MaintenanceReminder
        {
            VehicleId = vehicleId,
            CreatedByUserId = customerUserId,
            RelatedBookingId = request.RelatedBookingId,
            Title = request.Title.Trim(),
            Description = NormalizeOptionalValue(request.Description),
            DueDate = dueDate,
            DueMileage = request.DueMileage,
            Status = MaintenanceReminderStatus.Active
        };

        // Step: Stage the entity change in the current database context.
        _context.MaintenanceReminders.Add(reminder);

        // Step: Persist the validated changes to the database.
        await _context.SaveChangesAsync();

        var createdReminder = await GetCustomerReminderQuery(customerUserId)
            .FirstAsync(existingReminder =>
                existingReminder.MaintenanceReminderId ==
                reminder.MaintenanceReminderId
            );

        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<MaintenanceReminderResponse>.SuccessResponse(
                ToResponse(createdReminder, DateTimeOffset.UtcNow),
                "Maintenance reminder created successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Updates a vehicle's recorded mileage and recalculates affected maintenance-reminder information for the authenticated customer.
    //
    // Called by:
    // The PUT /api/vehicles/{vehicleId:guid}/mileage endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - vehicleId: The unique identifier used to locate or scope the relevant vehicle record.
    // - request: The request DTO containing the values submitted by the API caller.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    // 4. Persists the validated state changes to the database.
    // 5. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - HTTP 400 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    // - Submitted data is missing, malformed, or violates a validation rule.
    [HttpPut("vehicles/{vehicleId:guid}/mileage")]
    public async Task<ActionResult<ApiResponse<MaintenanceReminderResponse>>>
        UpdateVehicleMileage(
            Guid vehicleId,
            [FromBody] UpdateVehicleMileageRequest request
        )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Load the requested record and allow a missing result to be handled safely.
        var vehicle = await _context.Vehicles
            .FirstOrDefaultAsync(existingVehicle =>
                existingVehicle.VehicleId == vehicleId &&
                existingVehicle.OwnerUserId == customerUserId &&
                existingVehicle.IsActive
            );

        // Step: Stop when the required record or value could not be found.
        if (vehicle is null)
        {
            return VehicleNotFoundResponse();
        }

        // Step: Apply the optional value or filter only when it was supplied.
        if (vehicle.MileageKm.HasValue &&
            request.MileageKm < vehicle.MileageKm.Value)
        {
            return BadRequest(new ApiErrorResponse
            {
                Code = "MILEAGE_CANNOT_DECREASE",
                Message = "Vehicle mileage cannot be lower than the recorded mileage.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        vehicle.MileageKm = request.MileageKm;
        vehicle.MileageUpdatedAt = DateTimeOffset.UtcNow;
        // Step: Apply the validated state change and record its associated details or timestamp.
        vehicle.UpdatedAt = DateTimeOffset.UtcNow;

        // Step: Persist the validated changes to the database.
        await _context.SaveChangesAsync();

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<MaintenanceReminderResponse>.SuccessResponse(
                new MaintenanceReminderResponse
                {
                    VehicleId = vehicle.VehicleId,
                    VehicleRegistrationNumber = vehicle.RegistrationNumber,
                    CurrentMileageKm = vehicle.MileageKm
                },
                "Vehicle mileage updated successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Completes maintenance reminder, records the relevant completion details, and persists the resulting workflow state.
    //
    // Called by:
    // The PUT /api/maintenance-reminders/{reminderId:guid}/complete endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - reminderId: The unique identifier used to locate or scope the relevant reminder record.
    // - request: The request DTO containing the values submitted by the API caller.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    // 4. Persists the validated state changes to the database.
    // 5. Maps internal entities or service results into DTOs defined by the public API contract.
    // 6. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - HTTP 409 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    // - The requested state change conflicts with current data or another request updated the record first.
    [HttpPut("maintenance-reminders/{reminderId:guid}/complete")]
    public async Task<
        ActionResult<ApiResponse<MaintenanceReminderResponse>>
    > CompleteMaintenanceReminder(
        Guid reminderId,
        [FromBody] CompleteMaintenanceReminderRequest request
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Load the requested record and allow a missing result to be handled safely.
        var reminder = await GetCustomerReminderQuery(
                customerUserId,
                tracking: true
            )
            .FirstOrDefaultAsync(existingReminder =>
                existingReminder.MaintenanceReminderId == reminderId
            );

        // Step: Stop when the required record or value could not be found.
        if (reminder is null)
        {
            return ReminderNotFoundResponse();
        }

        // Step: Enforce the allowed status and state-transition rules.
        if (reminder.Status != MaintenanceReminderStatus.Active)
        {
            return Conflict(new ApiErrorResponse
            {
                Code = "REMINDER_CANNOT_BE_COMPLETED",
                Message = "Only active reminders can be completed.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Step: Apply the validated state change and record its associated details or timestamp.
        reminder.Status = MaintenanceReminderStatus.Completed;
        reminder.CompletedByUserId = customerUserId;
        // Step: Apply the validated state change and record its associated details or timestamp.
        reminder.CompletedAt = DateTimeOffset.UtcNow;
        reminder.CompletionNotes =
            NormalizeOptionalValue(request.CompletionNotes);

        // Step: Apply the validated state change and record its associated details or timestamp.
        reminder.UpdatedAt = DateTimeOffset.UtcNow;

        // Step: Persist the validated changes to the database.
        await _context.SaveChangesAsync();

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<MaintenanceReminderResponse>.SuccessResponse(
                ToResponse(reminder, DateTimeOffset.UtcNow),
                "Maintenance reminder completed successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Dismisses maintenance reminder for the authenticated user while preserving the underlying historical record.
    //
    // Called by:
    // The PUT /api/maintenance-reminders/{reminderId:guid}/dismiss endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - reminderId: The unique identifier used to locate or scope the relevant reminder record.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    // 4. Persists the validated state changes to the database.
    // 5. Maps internal entities or service results into DTOs defined by the public API contract.
    // 6. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - HTTP 409 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    // - The requested state change conflicts with current data or another request updated the record first.
    [HttpPut("maintenance-reminders/{reminderId:guid}/dismiss")]
    public async Task<
        ActionResult<ApiResponse<MaintenanceReminderResponse>>
    > DismissMaintenanceReminder(Guid reminderId)
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Load the requested record and allow a missing result to be handled safely.
        var reminder = await GetCustomerReminderQuery(
                customerUserId,
                tracking: true
            )
            .FirstOrDefaultAsync(existingReminder =>
                existingReminder.MaintenanceReminderId == reminderId
            );

        // Step: Stop when the required record or value could not be found.
        if (reminder is null)
        {
            return ReminderNotFoundResponse();
        }

        // Step: Enforce the allowed status and state-transition rules.
        if (reminder.Status != MaintenanceReminderStatus.Active)
        {
            return Conflict(new ApiErrorResponse
            {
                Code = "REMINDER_CANNOT_BE_DISMISSED",
                Message = "Only active reminders can be dismissed.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Step: Apply the validated state change and record its associated details or timestamp.
        reminder.Status = MaintenanceReminderStatus.Dismissed;
        // Step: Apply the validated state change and record its associated details or timestamp.
        reminder.UpdatedAt = DateTimeOffset.UtcNow;

        // Step: Persist the validated changes to the database.
        await _context.SaveChangesAsync();

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<MaintenanceReminderResponse>.SuccessResponse(
                ToResponse(reminder, DateTimeOffset.UtcNow),
                "Maintenance reminder dismissed successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Builds the reusable Entity Framework query that scopes maintenance reminders to the authenticated customer.
    //
    // Called by:
    // Other methods in MaintenanceRemindersApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - customerUserId: The unique identifier used to locate or scope the relevant customer user record.
    // - tracking: The tracking value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    //
    // Returns:
    // - A IQueryable<MaintenanceReminder> used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private IQueryable<MaintenanceReminder> GetCustomerReminderQuery(
        string customerUserId,
        bool tracking = false
    )
    {
        // Step: Load the records and related data required by this operation.
        var query = _context.MaintenanceReminders
            .Include(reminder => reminder.Vehicle)
            .Include(reminder => reminder.RelatedBooking)
            .Where(reminder =>
                reminder.Vehicle.OwnerUserId == customerUserId
            );

        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return tracking ? query : query.AsNoTracking();
    }

    // Purpose:
    // Reads the current authenticated user identifier from the claims stored in the JWT access token.
    //
    // Called by:
    // Other methods in MaintenanceRemindersApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    //
    // Returns:
    // - A string? used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private string? GetCurrentUserId()
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    // Purpose:
    // Builds the standard HTTP 401 response returned when the authenticated user cannot be identified.
    //
    // Called by:
    // Other methods in MaintenanceRemindersApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A UnauthorizedObjectResult used by the calling controller method.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    private UnauthorizedObjectResult UnauthorizedResponse()
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return Unauthorized(new ApiErrorResponse
        {
            Code = "UNAUTHENTICATED",
            Message = "Authentication is required.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Maps internal application data into vehicle not found so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in MaintenanceRemindersApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A NotFoundObjectResult used by the calling controller method.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    private NotFoundObjectResult VehicleNotFoundResponse()
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return NotFound(new ApiErrorResponse
        {
            Code = "VEHICLE_NOT_FOUND",
            Message = "Vehicle not found.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Maps internal application data into reminder not found so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in MaintenanceRemindersApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A NotFoundObjectResult used by the calling controller method.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    private NotFoundObjectResult ReminderNotFoundResponse()
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return NotFound(new ApiErrorResponse
        {
            Code = "MAINTENANCE_REMINDER_NOT_FOUND",
            Message = "Maintenance reminder not found.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Trims an optional text value and converts blank input to null so downstream comparisons and persistence remain consistent.
    //
    // Called by:
    // Other methods in MaintenanceRemindersApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - value: The value value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Normalizes and validates submitted values before they reach persistence or external services.
    //
    // Returns:
    // - A string? used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private static string? NormalizeOptionalValue(string? value)
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    // Purpose:
    // Maps internal application data into to response so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in MaintenanceRemindersApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - reminder: The reminder value supplied by model binding or the calling method.
    // - now: The now value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Creates or publishes the related notification so affected users can see the workflow change.
    //
    // Returns:
    // - A MaintenanceReminderResponse used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private static MaintenanceReminderResponse ToResponse(
        MaintenanceReminder reminder,
        DateTimeOffset now
    )
    {
        var isActive =
            reminder.Status == MaintenanceReminderStatus.Active;

        var isDueByDate = isActive &&
            reminder.DueDate.HasValue &&
            reminder.DueDate.Value <= now;

        var isDueByMileage = isActive &&
            reminder.DueMileage.HasValue &&
            reminder.Vehicle?.MileageKm.HasValue == true &&
            reminder.Vehicle.MileageKm.Value >= reminder.DueMileage.Value;

        // Step: Return the completed result object to the caller.
        return new MaintenanceReminderResponse
        {
            MaintenanceReminderId = reminder.MaintenanceReminderId,
            VehicleId = reminder.VehicleId,

            VehicleRegistrationNumber =
                reminder.Vehicle?.RegistrationNumber ?? string.Empty,

            CurrentMileageKm = reminder.Vehicle?.MileageKm,

            RelatedBookingId = reminder.RelatedBookingId,

            RelatedBookingReference =
                reminder.RelatedBooking?.BookingReference,

            Title = reminder.Title,
            Description = reminder.Description,
            DueDate = reminder.DueDate,
            DueMileage = reminder.DueMileage,
            Status = reminder.Status,

            IsDue = isDueByDate || isDueByMileage,
            IsDueByDate = isDueByDate,
            IsDueByMileage = isDueByMileage,

            UpcomingNotificationSentAt =
                reminder.UpcomingNotificationSentAt,

            OverdueNotificationSentAt =
                reminder.OverdueNotificationSentAt,

            CompletedAt = reminder.CompletedAt,
            CompletionNotes = reminder.CompletionNotes,
            CreatedAt = reminder.CreatedAt,
            UpdatedAt = reminder.UpdatedAt
        };
    }
}
