using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.Bookings;
using AutoCare.DTOs.MechanicBookings;
using AutoCare.Models;
using AutoCare.Models.Enums;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles mechanic bookings HTTP requests under /api/mechanic/bookings. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Access is restricted by the controller authorization policy (AppRoles.Mechanic).
[ApiController]
[Route("api/mechanic/bookings")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Mechanic
)]
public class MechanicBookingsApiController : ControllerBase
{
    private readonly IMechanicWorkService _mechanicWorkService;

    // Purpose:
    // Initializes MechanicBookingsApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates MechanicBookingsApiController.
    //
    // Inputs:
    // - mechanicWorkService: The injected application abstraction responsible for its related workflow or external integration.
    //
    // Process:
    // 1. Stores the dependencies supplied by ASP.NET Core dependency injection so later request handlers can reuse them.
    //
    // Returns:
    // - A fully initialized controller instance ready to process requests.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    public MechanicBookingsApiController(
        IMechanicWorkService mechanicWorkService
    )
    {
        // Step: Retain the mechanic work service dependency so later controller operations can use it through dependency injection.
        _mechanicWorkService = mechanicWorkService;
    }

    // Purpose:
    // Retrieves assigned bookings belonging to the currently authenticated user while enforcing account-level data isolation.
    //
    // Called by:
    // The GET /api/mechanic/bookings endpoint. The controller requires an authenticated JWT with role AppRoles.Mechanic.
    //
    // Inputs:
    // - status: The status value supplied by model binding or the calling method.
    // - pageNumber: A pagination value controlling which records are returned.
    // - pageSize: A pagination value controlling which records are returned.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Maps internal entities or service results into DTOs defined by the public API contract.
    // 4. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    [HttpGet]
    public async Task<
        ActionResult<ApiResponse<PagedResult<MechanicBookingResponse>>>
    > GetMyAssignedBookings(
        [FromQuery] BookingStatus? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var mechanicUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(mechanicUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the get my assigned bookings operation to mechanic work service, which owns the related business rules.
        var page = await _mechanicWorkService
            .GetMyAssignedBookingsAsync(
                mechanicUserId,
                status,
                pageNumber,
                pageSize,
                HttpContext.RequestAborted
            );

        // Step: Create the new object using the validated data required by this operation.
        var result = new PagedResult<MechanicBookingResponse>
        {
            Items = page.Items.Select(ToResponse).ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        };

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<PagedResult<MechanicBookingResponse>>
                .SuccessResponse(
                    result,
                    "Assigned bookings retrieved successfully.",
                    HttpContext.TraceIdentifier
                )
        );
    }

    // Purpose:
    // Retrieves assigned booking required by the current workflow and returns a controlled result when the requested data is unavailable.
    //
    // Called by:
    // The GET /api/mechanic/bookings/{bookingId:guid} endpoint. The controller requires an authenticated JWT with role AppRoles.Mechanic.
    //
    // Inputs:
    // - bookingId: The unique identifier used to locate or scope the relevant booking record.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Delegates the main business operation to the relevant application service instead of placing domain logic in the controller.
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
    [HttpGet("{bookingId:guid}")]
    public async Task<ActionResult<ApiResponse<MechanicBookingResponse>>>
        GetAssignedBooking(Guid bookingId)
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var mechanicUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(mechanicUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the get assigned booking operation to mechanic work service, which owns the related business rules.
        var booking = await _mechanicWorkService.GetAssignedBookingAsync(
            bookingId,
            mechanicUserId,
            HttpContext.RequestAborted
        );

        // Step: Stop when the required record or value could not be found.
        if (booking is null)
        {
            return AssignedBookingNotFoundResponse();
        }

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<MechanicBookingResponse>.SuccessResponse(
                ToResponse(booking),
                "Assigned booking retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Starts mechanic work on an assigned booking after validating assignment ownership and the booking's current state.
    //
    // Called by:
    // The PUT /api/mechanic/bookings/{bookingId:guid}/start endpoint. The controller requires an authenticated JWT with role AppRoles.Mechanic.
    //
    // Inputs:
    // - bookingId: The unique identifier used to locate or scope the relevant booking record.
    // - request: The request DTO containing the values submitted by the API caller.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Delegates the main business operation to the relevant application service instead of placing domain logic in the controller.
    // 4. Maps internal entities or service results into DTOs defined by the public API contract.
    // 5. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - The requested state change conflicts with current data or another request updated the record first.
    // - The database rejects or cannot persist the requested change.
    [HttpPut("{bookingId:guid}/start")]
    public async Task<ActionResult<ApiResponse<MechanicBookingResponse>>>
        StartWork(
            Guid bookingId,
            [FromBody] WorkStatusRequest request
        )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var mechanicUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(mechanicUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Run the main operation inside structured error handling.
        try
        {
            // Step: Delegate the start operation to mechanic work service, which owns the related business rules.
            var result = await _mechanicWorkService.StartAsync(
                bookingId,
                mechanicUserId,
                request.Notes,
                HttpContext.RequestAborted
            );

            // Step: Handle the failed operation result before returning a success response.
            if (!result.Succeeded)
            {
                return WorkFailureResponse(
                    result.Failure,
                    startOperation: true
                );
            }

            return Ok(
                ApiResponse<MechanicBookingResponse>.SuccessResponse(
                    ToResponse(result.Booking!),
                    "Work started successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateConcurrencyException)
        {
            return ConflictResponse(
                "BOOKING_START_CONFLICT",
                "The booking changed while this request was being processed. Refresh and try again."
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateException)
        {
            return ConflictResponse(
                "BOOKING_START_SAVE_FAILED",
                "Work could not be started. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Adds a progress update to an assigned booking and records the mechanic's latest work status for later visibility.
    //
    // Called by:
    // The POST /api/mechanic/bookings/{bookingId:guid}/progress endpoint. The controller requires an authenticated JWT with role AppRoles.Mechanic.
    //
    // Inputs:
    // - bookingId: The unique identifier used to locate or scope the relevant booking record.
    // - request: The request DTO containing the values submitted by the API caller.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Delegates the main business operation to the relevant application service instead of placing domain logic in the controller.
    // 4. Maps internal entities or service results into DTOs defined by the public API contract.
    // 5. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - The requested state change conflicts with current data or another request updated the record first.
    // - The database rejects or cannot persist the requested change.
    [HttpPost("{bookingId:guid}/progress")]
    public async Task<ActionResult<ApiResponse<MechanicBookingResponse>>>
        AddProgressUpdate(
            Guid bookingId,
            [FromBody] WorkStatusRequest request
        )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var mechanicUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(mechanicUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Run the main operation inside structured error handling.
        try
        {
            // Step: Delegate the add progress operation to mechanic work service, which owns the related business rules.
            var result = await _mechanicWorkService.AddProgressAsync(
                bookingId,
                mechanicUserId,
                request.Notes,
                HttpContext.RequestAborted
            );

            // Step: Handle the failed operation result before returning a success response.
            if (!result.Succeeded)
            {
                return WorkFailureResponse(
                    result.Failure,
                    progressOperation: true
                );
            }

            return Ok(
                ApiResponse<MechanicBookingResponse>.SuccessResponse(
                    ToResponse(result.Booking!),
                    "Progress update added successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateConcurrencyException)
        {
            return ConflictResponse(
                "PROGRESS_UPDATE_CONFLICT",
                "The booking changed while this progress update was being saved. Refresh and try again."
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateException)
        {
            return ConflictResponse(
                "PROGRESS_UPDATE_SAVE_FAILED",
                "The progress update could not be saved. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Completes work, records the relevant completion details, and persists the resulting workflow state.
    //
    // Called by:
    // The PUT /api/mechanic/bookings/{bookingId:guid}/complete endpoint. The controller requires an authenticated JWT with role AppRoles.Mechanic.
    //
    // Inputs:
    // - bookingId: The unique identifier used to locate or scope the relevant booking record.
    // - request: The request DTO containing the values submitted by the API caller.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Delegates the main business operation to the relevant application service instead of placing domain logic in the controller.
    // 4. Maps internal entities or service results into DTOs defined by the public API contract.
    // 5. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - The requested state change conflicts with current data or another request updated the record first.
    // - The database rejects or cannot persist the requested change.
    [HttpPut("{bookingId:guid}/complete")]
    public async Task<ActionResult<ApiResponse<MechanicBookingResponse>>>
        CompleteWork(
            Guid bookingId,
            [FromBody] WorkStatusRequest request
        )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var mechanicUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(mechanicUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Run the main operation inside structured error handling.
        try
        {
            // Step: Delegate the complete operation to mechanic work service, which owns the related business rules.
            var result = await _mechanicWorkService.CompleteAsync(
                bookingId,
                mechanicUserId,
                request.Notes,
                HttpContext.RequestAborted
            );

            // Step: Handle the failed operation result before returning a success response.
            if (!result.Succeeded)
            {
                return WorkFailureResponse(
                    result.Failure,
                    completionOperation: true
                );
            }

            return Ok(
                ApiResponse<MechanicBookingResponse>.SuccessResponse(
                    ToResponse(result.Booking!),
                    "Work completed successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            return ConflictResponse(
                "INVENTORY_DEDUCTION_CONFLICT",
                "Inventory changed while this service was being completed. Refresh and try again."
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateConcurrencyException)
        {
            return ConflictResponse(
                "BOOKING_COMPLETION_CONFLICT",
                "The booking changed while this completion request was being processed. Refresh and try again."
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateException)
        {
            return ConflictResponse(
                "INVENTORY_DEDUCTION_CONFLICT",
                "Reserved parts could not be deducted. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Reads the current authenticated user identifier from the claims stored in the JWT access token.
    //
    // Called by:
    // Other methods in MechanicBookingsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Other methods in MechanicBookingsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Maps internal application data into assigned booking not found so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in MechanicBookingsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    private NotFoundObjectResult AssignedBookingNotFoundResponse()
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return NotFound(new ApiErrorResponse
        {
            Code = "ASSIGNED_BOOKING_NOT_FOUND",
            Message = "Assigned booking not found.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Maps internal application data into work failure so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in MechanicBookingsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - failure: The failure value supplied by model binding or the calling method.
    // - startOperation: The start operation value supplied by model binding or the calling method.
    // - progressOperation: The progress operation value supplied by model binding or the calling method.
    // - completionOperation: The completion operation value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A ObjectResult used by the calling controller method.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    // - Submitted data is missing, malformed, or violates a validation rule.
    // - The requested state change conflicts with current data or another request updated the record first.
    private ObjectResult WorkFailureResponse(
        MechanicWorkFailure failure,
        bool startOperation = false,
        bool progressOperation = false,
        bool completionOperation = false
    )
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return failure switch
        {
            MechanicWorkFailure.AssignedBookingNotFound =>
                AssignedBookingNotFoundResponse(),

            MechanicWorkFailure.InvalidWorkNotes =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_WORK_NOTES",
                    Message =
                        "Work notes must contain at least 3 characters.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            MechanicWorkFailure.BookingCannotBeStarted =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "BOOKING_CANNOT_BE_STARTED",
                    Message = "Only assigned bookings can be started.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            MechanicWorkFailure.BookingNotInProgress =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "BOOKING_NOT_IN_PROGRESS",
                    Message =
                        "Progress updates can only be added while work is in progress.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            MechanicWorkFailure.BookingCannotBeCompleted =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "BOOKING_CANNOT_BE_COMPLETED",
                    Message =
                        "Only in-progress bookings can be completed.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            MechanicWorkFailure.PartReservationNotAvailable =>
                ConflictResponse(
                    "PART_RESERVATION_NOT_AVAILABLE",
                    "A reserved part is missing or no longer available for an approved repair recommendation."
                ),

            MechanicWorkFailure.InventoryUnavailable =>
                ConflictResponse(
                    "INVENTORY_DEDUCTION_CONFLICT",
                    "Reserved parts could not be deducted because inventory is no longer available."
                ),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "MECHANIC_WORK_OPERATION_FAILED",
                    Message =
                        "The mechanic work operation could not be completed.",
                    TraceId = HttpContext.TraceIdentifier
                }
            )
        };
    }

    // Purpose:
    // Maps internal application data into conflict so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in MechanicBookingsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - code: A value used to construct the controlled error response shown to the caller.
    // - message: A value used to construct the controlled error response shown to the caller.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A ConflictObjectResult used by the calling controller method.
    //
    // Expected failure cases:
    // - The requested state change conflicts with current data or another request updated the record first.
    private ConflictObjectResult ConflictResponse(
        string code,
        string message
    )
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return Conflict(new ApiErrorResponse
        {
            Code = code,
            Message = message,
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Maps internal application data into to response so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in MechanicBookingsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - booking: The booking value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Maps internal entities or service results into DTOs defined by the public API contract.
    //
    // Returns:
    // - A MechanicBookingResponse used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private static MechanicBookingResponse ToResponse(
        ServiceBooking booking
    )
    {
        // Step: Return the completed result object to the caller.
        return new MechanicBookingResponse
        {
            BookingId = booking.BookingId,
            BookingReference = booking.BookingReference,

            CustomerFullName =
                booking.CustomerUser?.FullName ?? string.Empty,

            CustomerEmail =
                booking.CustomerUser?.Email ?? string.Empty,

            VehicleId = booking.VehicleId,

            VehicleRegistrationNumber =
                booking.Vehicle?.RegistrationNumber ?? string.Empty,

            VehicleDescription = BuildVehicleDescription(booking.Vehicle),

            RequestedAppointmentAt = booking.RequestedAppointmentAt,
            ScheduledAppointmentAt = booking.ScheduledAppointmentAt,
            Status = booking.Status,
            CustomerNotes = booking.CustomerNotes,
            AdminNotes = booking.AdminNotes,

            ServiceItems = booking.BookingServiceItems
                .OrderBy(item => item.ServiceNameSnapshot)
                .Select(item => new BookingServiceItemResponse
                {
                    ServiceTypeId = item.ServiceTypeId,
                    ServiceName = item.ServiceNameSnapshot,
                    BasePrice = item.BasePriceAtBooking,
                    EstimatedDurationMinutes =
                        item.EstimatedDurationMinutesAtBooking
                })
                .ToList(),

            ProgressUpdates = booking.ProgressUpdates
                .OrderByDescending(update => update.CreatedAt)
                .Select(update => new ProgressUpdateResponse
                {
                    ServiceProgressUpdateId =
                        update.ServiceProgressUpdateId,

                    Status = update.Status,
                    Notes = update.Notes,

                    MechanicFullName =
                        update.MechanicUser?.FullName ?? string.Empty,

                    CreatedAt = update.CreatedAt
                })
                .ToList(),

            CreatedAt = booking.CreatedAt,
            UpdatedAt = booking.UpdatedAt
        };
    }

    // Purpose:
    // Builds a concise vehicle description from the available registration, manufacturer, model, and variant data.
    //
    // Called by:
    // Other methods in MechanicBookingsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - vehicle: The vehicle value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Normalizes and validates submitted values before they reach persistence or external services.
    //
    // Returns:
    // - A string used by the calling controller method.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    private static string BuildVehicleDescription(Vehicle? vehicle)
    {
        // Step: Stop when the required record or value could not be found.
        if (vehicle is null)
        {
            return string.Empty;
        }

        // Step: Create the new object using the validated data required by this operation.
        var parts = new[]
        {
            vehicle.Manufacturer,
            vehicle.Model,
            vehicle.Variant,
            vehicle.ModelYear?.ToString()
        }
        .Where(value => !string.IsNullOrWhiteSpace(value));

        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return string.Join(" ", parts);
    }
}
