using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.AdminBookings;
using AutoCare.Models.Enums;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller responsibility:
// Provides administrator-only endpoints for viewing bookings, confirming or
// rejecting pending bookings, identifying eligible mechanics, and assigning a
// mechanic to a booking. The controller delegates workflow rules to
// IAdminBookingManagementService and translates service-layer results into
// stable HTTP responses for the administration portal.
//
// Security and design notes:
// - Every endpoint requires a JWT containing the Admin role.
// - Business rules remain in services or explicit workflow code; the controller
//   owns HTTP binding, response mapping, and safe error translation.
[ApiController]
[Route("api/admin/bookings")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Admin
)]
public class AdminBookingsApiController : ControllerBase
{
    private readonly IAdminBookingManagementService
        _adminBookingManagementService;

    // Purpose:
    // Initializes AdminBookingsApiController and stores the dependencies required
    // by its API request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when the controller is instantiated for an
    // incoming request.
    //
    // Inputs:
    // - adminBookingManagementService (IAdminBookingManagementService): Injected
    // application service that owns the related business workflow and data access.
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
    public AdminBookingsApiController(
        IAdminBookingManagementService adminBookingManagementService
    )
    {
        // Store `adminBookingManagementService` in `_adminBookingManagementService` so later request handlers can reuse the injected dependency.
        _adminBookingManagementService = adminBookingManagementService;
    }

    // Purpose:
    // Retrieves bookings required by the administration workflow and maps the
    // stored data into API response models.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/bookings
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - status (BookingStatus?): Optional status value used to limit the returned
    // records.
    // - pageNumber (int): One-based page number requested by the API caller.
    // - pageSize (int): Maximum number of records to include in the returned page.
    //
    // Process:
    // 1. Delegates the get bookings business operation to
    // `_adminBookingManagementService.GetBookingsAsync`, which owns the related
    // domain validation and persistence rules.
    // 2. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    [HttpGet]
    public async Task<
        ActionResult<ApiResponse<PagedResult<AdminBookingResponse>>>
    > GetBookings(
        [FromQuery] BookingStatus? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10
    )
    {
        // Delegate the get bookings workflow to `_adminBookingManagementService.GetBookingsAsync`, where the related business rules are enforced.
        var page = await _adminBookingManagementService
            .GetBookingsAsync(
                status,
                pageNumber,
                pageSize,
                HttpContext.RequestAborted
            );

        // Build a new `PagedResult<AdminBookingResponse>` from the validated values required by this workflow.
        var result = new PagedResult<AdminBookingResponse>
        {
            Items = page.Items
                .Select(AdminBookingResponseMapper.ToResponse)
                .ToList(),

            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        };

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<PagedResult<AdminBookingResponse>>
                .SuccessResponse(
                    result,
                    "Bookings retrieved successfully.",
                    HttpContext.TraceIdentifier
                )
        );
    }

    // Purpose:
    // Retrieves the requested booking and its related data, returning a controlled
    // not-found result when no matching record exists.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/bookings/{bookingId:guid}
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - bookingId (Guid): Unique identifier of the booking being read or changed.
    //
    // Process:
    // 1. Delegates the get booking business operation to
    // `_adminBookingManagementService.GetBookingAsync`, which owns the related
    // domain validation and persistence rules.
    // 2. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 404 when the requested record does not exist.
    //
    // Failure handling:
    // - Missing target records produce HTTP 404 through the controller's shared
    // not-found helper.
    [HttpGet("{bookingId:guid}")]
    public async Task<ActionResult<ApiResponse<AdminBookingResponse>>>
        GetBooking(Guid bookingId)
    {
        // Delegate the get booking workflow to `_adminBookingManagementService.GetBookingAsync`, where the related business rules are enforced.
        var booking = await _adminBookingManagementService
            .GetBookingAsync(
                bookingId,
                HttpContext.RequestAborted
            );

        // Stop the workflow when the required record or value could not be found.
        if (booking is null)
        {
            // Return HTTP 404 using the controller's standardized not-found response.
            return BookingNotFoundResponse();
        }

        // Map internal entities into API response DTOs so persistence-only data is not exposed.
        return Ok(
            ApiResponse<AdminBookingResponse>.SuccessResponse(
                AdminBookingResponseMapper.ToResponse(booking),
                "Booking retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves active mechanic accounts, optionally limited to mechanics assigned
    // to a specific service centre.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/bookings/mechanics
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - serviceCentreId (Guid?): Unique identifier of the service centre that
    // scopes the operation.
    //
    // Process:
    // 1. Delegates the get mechanics business operation to
    // `_adminBookingManagementService.GetMechanicsAsync`, which owns the related
    // domain validation and persistence rules.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    [HttpGet("mechanics")]
    public async Task<ActionResult<ApiResponse<List<MechanicResponse>>>>
        GetMechanics([FromQuery] Guid? serviceCentreId = null)
    {
        // Delegate the get mechanics workflow to `_adminBookingManagementService.GetMechanicsAsync`, where the related business rules are enforced.
        var mechanics = await _adminBookingManagementService
            .GetMechanicsAsync(
                serviceCentreId,
                HttpContext.RequestAborted
            );

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<List<MechanicResponse>>.SuccessResponse(
                mechanics.ToList(),
                serviceCentreId.HasValue
                    ? "Active mechanics assigned to the service centre retrieved successfully."
                    : "Active mechanics retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves mechanics who satisfy the booking service-centre and availability
    // rules and can therefore be assigned to the selected booking.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/bookings/{bookingId:guid}/eligible-mechanics
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - bookingId (Guid): Unique identifier of the booking being read or changed.
    //
    // Process:
    // 1. Delegates the get eligible mechanics business operation to
    // `_adminBookingManagementService.GetEligibleMechanicsAsync`, which owns the
    // related domain validation and persistence rules.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    //
    // Failure handling:
    // - Expected business-rule failures are translated by a shared response-
    // mapping helper.
    [HttpGet("{bookingId:guid}/eligible-mechanics")]
    public async Task<ActionResult<ApiResponse<List<MechanicResponse>>>>
        GetEligibleMechanicsForBooking(Guid bookingId)
    {
        // Delegate the get eligible mechanics workflow to `_adminBookingManagementService.GetEligibleMechanicsAsync`, where the related business rules are enforced.
        var result = await _adminBookingManagementService
            .GetEligibleMechanicsAsync(
                bookingId,
                HttpContext.RequestAborted
            );

        // Stop when the service reports failure and translate its validation details into the appropriate API error response.
        if (!result.Succeeded)
        {
            // Return the completed helper or endpoint result to the calling code.
            return LookupFailureResponse(result.Failure);
        }

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<List<MechanicResponse>>.SuccessResponse(
                result.Mechanics.ToList(),
                "Eligible mechanics for this booking retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Confirms a pending booking after validating the selected schedule and
    // service centre, then records the administrator responsible for the decision.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - PUT /api/admin/bookings/{bookingId:guid}/confirm
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - bookingId (Guid): Unique identifier of the booking being read or changed.
    // - request (ConfirmBookingRequest): Validated request DTO populated from the
    // submitted JSON request body.
    //
    // Process:
    // 1. Resolves the authenticated administrator or user ID from JWT claims
    // before performing an attributable or user-specific operation.
    // 2. Delegates the confirm business operation to
    // `_adminBookingManagementService.ConfirmAsync`, which owns the related domain
    // validation and persistence rules.
    // 3. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    // - HTTP 401 when the authenticated user cannot be resolved from the JWT
    // claims.
    //
    // Failure handling:
    // - A concurrent update is converted into HTTP 409 so stale data is not
    // silently overwritten.
    // - A database save failure is converted into a controlled conflict response
    // without exposing persistence details.
    // - Missing authenticated user claims produce HTTP 401 before protected data
    // is changed.
    // - Expected business-rule failures are translated by a shared response-
    // mapping helper.
    [HttpPut("{bookingId:guid}/confirm")]
    public async Task<ActionResult<ApiResponse<AdminBookingResponse>>>
        ConfirmBooking(
            Guid bookingId,
            [FromBody] ConfirmBookingRequest request
        )
    {
        // Resolve the authenticated user ID from JWT claims before performing an attributable or protected operation.
        var adminUserId = GetCurrentUserId();

        // Reject the request when the required identity or text value is missing or blank.
        if (string.IsNullOrWhiteSpace(adminUserId))
        {
            // Return HTTP 401 because the authenticated account could not be resolved.
            return UnauthorizedResponse();
        }

        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the confirm workflow to `_adminBookingManagementService.ConfirmAsync`, where the related business rules are enforced.
            var result = await _adminBookingManagementService
                .ConfirmAsync(
                    bookingId,
                    adminUserId,
                    request,
                    HttpContext.RequestAborted
                );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return OperationFailureResponse(result.Failure);
            }

            // Return HTTP 200 with the requested or updated data and the current trace identifier.
            return Ok(
                ApiResponse<AdminBookingResponse>.SuccessResponse(
                    AdminBookingResponseMapper.ToResponse(result.Booking!),
                    "Booking confirmed successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Handle a concurrent update as HTTP 409 so a stale request cannot silently overwrite newer data.
        catch (DbUpdateConcurrencyException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "BOOKING_CONFIRMATION_CONFLICT",
                "The booking changed while confirmation was being processed. Refresh and try again."
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "BOOKING_CONFIRMATION_SAVE_FAILED",
                "The booking could not be confirmed. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Rejects a pending booking after validating the rejection reason and current
    // booking state.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - PUT /api/admin/bookings/{bookingId:guid}/reject
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - bookingId (Guid): Unique identifier of the booking being read or changed.
    // - request (RejectBookingRequest): Validated request DTO populated from the
    // submitted JSON request body.
    //
    // Process:
    // 1. Delegates the reject business operation to
    // `_adminBookingManagementService.RejectAsync`, which owns the related domain
    // validation and persistence rules.
    // 2. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    //
    // Failure handling:
    // - A concurrent update is converted into HTTP 409 so stale data is not
    // silently overwritten.
    // - A database save failure is converted into a controlled conflict response
    // without exposing persistence details.
    // - Expected business-rule failures are translated by a shared response-
    // mapping helper.
    [HttpPut("{bookingId:guid}/reject")]
    public async Task<ActionResult<ApiResponse<AdminBookingResponse>>>
        RejectBooking(
            Guid bookingId,
            [FromBody] RejectBookingRequest request
        )
    {
        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the reject workflow to `_adminBookingManagementService.RejectAsync`, where the related business rules are enforced.
            var result = await _adminBookingManagementService
                .RejectAsync(
                    bookingId,
                    request,
                    HttpContext.RequestAborted
                );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return OperationFailureResponse(result.Failure);
            }

            // Return HTTP 200 with the requested or updated data and the current trace identifier.
            return Ok(
                ApiResponse<AdminBookingResponse>.SuccessResponse(
                    AdminBookingResponseMapper.ToResponse(result.Booking!),
                    "Booking rejected successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Handle a concurrent update as HTTP 409 so a stale request cannot silently overwrite newer data.
        catch (DbUpdateConcurrencyException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "BOOKING_REJECTION_CONFLICT",
                "The booking changed while rejection was being processed. Refresh and try again."
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "BOOKING_REJECTION_SAVE_FAILED",
                "The booking could not be rejected. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Assigns an eligible mechanic to a confirmed booking after validating
    // service-centre membership, availability, and booking state.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - PUT /api/admin/bookings/{bookingId:guid}/assign
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - bookingId (Guid): Unique identifier of the booking being read or changed.
    // - request (AssignMechanicRequest): Validated request DTO populated from the
    // submitted JSON request body.
    //
    // Process:
    // 1. Resolves the authenticated administrator or user ID from JWT claims
    // before performing an attributable or user-specific operation.
    // 2. Delegates the assign mechanic business operation to
    // `_adminBookingManagementService.AssignMechanicAsync`, which owns the related
    // domain validation and persistence rules.
    // 3. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    // - HTTP 401 when the authenticated user cannot be resolved from the JWT
    // claims.
    //
    // Failure handling:
    // - A PostgreSQL constraint failure is mapped to a stable conflict response,
    // commonly for duplicate data.
    // - A concurrent update is converted into HTTP 409 so stale data is not
    // silently overwritten.
    // - A database save failure is converted into a controlled conflict response
    // without exposing persistence details.
    // - Missing authenticated user claims produce HTTP 401 before protected data
    // is changed.
    [HttpPut("{bookingId:guid}/assign")]
    public async Task<ActionResult<ApiResponse<AdminBookingResponse>>>
        AssignMechanic(
            Guid bookingId,
            [FromBody] AssignMechanicRequest request
        )
    {
        // Resolve the authenticated user ID from JWT claims before performing an attributable or protected operation.
        var adminUserId = GetCurrentUserId();

        // Reject the request when the required identity or text value is missing or blank.
        if (string.IsNullOrWhiteSpace(adminUserId))
        {
            // Return HTTP 401 because the authenticated account could not be resolved.
            return UnauthorizedResponse();
        }

        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the assign mechanic workflow to `_adminBookingManagementService.AssignMechanicAsync`, where the related business rules are enforced.
            var result = await _adminBookingManagementService
                .AssignMechanicAsync(
                    bookingId,
                    adminUserId,
                    request,
                    HttpContext.RequestAborted
                );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return OperationFailureResponse(result.Failure);
            }

            // Return HTTP 200 with the requested or updated data and the current trace identifier.
            return Ok(
                ApiResponse<AdminBookingResponse>.SuccessResponse(
                    AdminBookingResponseMapper.ToResponse(result.Booking!),
                    "Mechanic assigned successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Handle the PostgreSQL constraint violation explicitly and return a stable conflict code to the caller.
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "BOOKING_ASSIGNMENT_CONFLICT",
                "The booking or mechanic schedule changed while this request was being processed. Refresh and try again."
            );
        }
        // Handle a concurrent update as HTTP 409 so a stale request cannot silently overwrite newer data.
        catch (DbUpdateConcurrencyException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "BOOKING_ASSIGNMENT_CONFLICT",
                "The booking assignment changed while this request was being processed. Refresh and try again."
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "BOOKING_ASSIGNMENT_SAVE_FAILED",
                "The booking assignment could not be saved. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Builds a consistent API error response for the lookup failure condition so
    // every calling endpoint returns the same status, code, message, and trace
    // identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (1 call site).
    //
    // Inputs:
    // - failure (AdminBookingFailure): Service-layer failure value describing why
    // the requested business operation did not succeed.
    //
    // Process:
    // 1. Translates the supplied failure or error information into a stable HTTP
    // status and `ApiErrorResponse` payload.
    //
    // Returns:
    // - HTTP 500 when an unexpected internal state prevents the workflow from
    // completing safely.
    // - HTTP 400 when submitted data or the current workflow state is invalid.
    // - HTTP 404 when the requested record does not exist.
    //
    // Failure handling:
    // - Missing target records produce HTTP 404 through the controller's shared
    // not-found helper.
    private ObjectResult LookupFailureResponse(
        AdminBookingFailure failure
    )
    {
        // Return the completed helper or endpoint result to the calling code.
        return failure switch
        {
            // Map the `BookingNotFound` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminBookingFailure.BookingNotFound =>
                BookingNotFoundResponse(),

            // Map the `BookingServiceCentreRequired` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminBookingFailure.BookingServiceCentreRequired =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "BOOKING_SERVICE_CENTRE_REQUIRED",
                    Message = "This booking does not have a selected service centre.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "ELIGIBLE_MECHANICS_LOOKUP_FAILED",
                    Message = "Eligible mechanics could not be retrieved.",
                    TraceId = HttpContext.TraceIdentifier
                }
            )
        };
    }

    // Purpose:
    // Builds a consistent API error response for the operation failure condition
    // so every calling endpoint returns the same status, code, message, and trace
    // identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (3 call sites).
    //
    // Inputs:
    // - failure (AdminBookingFailure): Service-layer failure value describing why
    // the requested business operation did not succeed.
    //
    // Process:
    // 1. Translates the supplied failure or error information into a stable HTTP
    // status and `ApiErrorResponse` payload.
    //
    // Returns:
    // - HTTP 500 when an unexpected internal state prevents the workflow from
    // completing safely.
    // - HTTP 404 when the requested record does not exist.
    // - HTTP 400 when submitted data or the current workflow state is invalid.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    //
    // Failure handling:
    // - Missing target records produce HTTP 404 through the controller's shared
    // not-found helper.
    private ObjectResult OperationFailureResponse(
        AdminBookingFailure failure
    )
    {
        // Return the completed helper or endpoint result to the calling code.
        return failure switch
        {
            // Map the `BookingNotFound` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminBookingFailure.BookingNotFound =>
                BookingNotFoundResponse(),

            // Map the `InvalidAppointmentTime` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminBookingFailure.InvalidAppointmentTime =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_APPOINTMENT_TIME",
                    Message = "The scheduled appointment time must be in the future.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `BookingCannotBeConfirmed` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminBookingFailure.BookingCannotBeConfirmed =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "BOOKING_CANNOT_BE_CONFIRMED",
                    Message = "Only pending bookings can be confirmed.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `RejectionReasonRequired` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminBookingFailure.RejectionReasonRequired =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "REJECTION_REASON_REQUIRED",
                    Message = "Provide a rejection reason with at least 5 characters.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `BookingCannotBeRejected` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminBookingFailure.BookingCannotBeRejected =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "BOOKING_CANNOT_BE_REJECTED",
                    Message = "Only pending bookings can be rejected.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `BookingCannotBeAssigned` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminBookingFailure.BookingCannotBeAssigned =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "BOOKING_CANNOT_BE_ASSIGNED",
                    Message = "Only confirmed or assigned bookings can be assigned.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `BookingNotScheduled` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminBookingFailure.BookingNotScheduled =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "BOOKING_NOT_SCHEDULED",
                    Message = "Confirm and schedule the booking before assigning a mechanic.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `BookingServiceCentreRequired` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminBookingFailure.BookingServiceCentreRequired =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "BOOKING_SERVICE_CENTRE_REQUIRED",
                    Message = "This booking does not have a selected service centre.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `MechanicNotFound` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminBookingFailure.MechanicNotFound =>
                NotFound(new ApiErrorResponse
                {
                    Code = "MECHANIC_NOT_FOUND",
                    Message = "The selected active mechanic was not found.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `MechanicNotAssignedToServiceCentre` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminBookingFailure.MechanicNotAssignedToServiceCentre =>
                ConflictResponse(
                    "MECHANIC_NOT_ASSIGNED_TO_SERVICE_CENTRE",
                    "The selected mechanic is not assigned to this booking's service centre."
                ),

            // Map the `MechanicScheduleConflict` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminBookingFailure.MechanicScheduleConflict =>
                ConflictResponse(
                    "MECHANIC_SCHEDULE_CONFLICT",
                    "This mechanic already has an overlapping booking."
                ),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "ADMIN_BOOKING_OPERATION_FAILED",
                    Message = "The booking operation could not be completed.",
                    TraceId = HttpContext.TraceIdentifier
                }
            )
        };
    }

    // Purpose:
    // Retrieves the requested booking and its related data, returning a controlled
    // not-found result when no matching record exists.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (2 call sites).
    //
    // Process:
    // 1. Performs the focused helper operation requested by the calling endpoint.
    //
    // Returns:
    // - The current Identity user ID, or null when the required claim is
    // unavailable.
    private string? GetCurrentUserId()
    {
        // Return the completed helper or endpoint result to the calling code.
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    // Purpose:
    // Builds a consistent API error response for the unauthorized condition so
    // every calling endpoint returns the same status, code, message, and trace
    // identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (2 call sites).
    //
    // Process:
    // 1. Translates the supplied failure or error information into a stable HTTP
    // status and `ApiErrorResponse` payload.
    //
    // Returns:
    // - HTTP 401 when the authenticated user cannot be resolved from the JWT
    // claims.
    private UnauthorizedObjectResult UnauthorizedResponse()
    {
        // Return HTTP 401 because the authenticated account could not be resolved.
        return Unauthorized(new ApiErrorResponse
        {
            Code = "UNAUTHENTICATED",
            Message = "Authentication is required.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Builds a consistent API error response for the booking not found condition
    // so every calling endpoint returns the same status, code, message, and trace
    // identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (3 call sites).
    //
    // Process:
    // 1. Translates the supplied failure or error information into a stable HTTP
    // status and `ApiErrorResponse` payload.
    //
    // Returns:
    // - HTTP 404 when the requested record does not exist.
    private NotFoundObjectResult BookingNotFoundResponse()
    {
        // Return HTTP 404 using the controller's standardized not-found response.
        return NotFound(new ApiErrorResponse
        {
            Code = "BOOKING_NOT_FOUND",
            Message = "Booking not found.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Builds a consistent API error response for the conflict condition so every
    // calling endpoint returns the same status, code, message, and trace
    // identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (9 call sites).
    //
    // Inputs:
    // - code (string): Stable machine-readable error code returned to the
    // frontend.
    // - message (string): Safe user-facing error message returned with the
    // response.
    //
    // Process:
    // 1. Translates the supplied failure or error information into a stable HTTP
    // status and `ApiErrorResponse` payload.
    //
    // Returns:
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    private ConflictObjectResult ConflictResponse(
        string code,
        string message
    )
    {
        // Return HTTP 409 with a stable application code describing the conflicting state.
        return Conflict(new ApiErrorResponse
        {
            Code = code,
            Message = message,
            TraceId = HttpContext.TraceIdentifier
        });
    }
}
