using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.Data;
using AutoCare.DTOs.RescheduleRequests;
using AutoCare.Models;
using AutoCare.Models.Enums;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using AutoCare.Common.Time;

namespace AutoCare.Controllers.Api;

// Controller responsibility:
// Provides administrator-only endpoints for reviewing booking reschedule
// requests submitted by customers. The controller loads each request with its
// related booking data, validates its current state, updates the associated
// booking when a request is approved, records the administrator's decision, and
// sends the relevant customer notification. Direct database operations are kept
// inside a transaction where multiple related records must change together.
//
// Security and design notes:
// - Every endpoint requires a JWT containing the Admin role.
// - Business rules remain in services or explicit workflow code; the controller
//   owns HTTP binding, response mapping, and safe error translation.
[ApiController]
[Route("api/admin/reschedule-requests")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Admin
)]
public class AdminBookingRescheduleRequestsApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;

    // Purpose:
    // Initializes AdminBookingRescheduleRequestsApiController and stores the
    // dependencies required by its API request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when the controller is instantiated for an
    // incoming request.
    //
    // Inputs:
    // - context (ApplicationDbContext): Entity Framework database context used to
    // query and persist AutoCare data.
    // - notificationService (INotificationService): Injected application service
    // that owns the related business workflow and data access.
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
    public AdminBookingRescheduleRequestsApiController(
        ApplicationDbContext context,
        INotificationService notificationService
    )
    {
        // Store `context` in `_context` so later request handlers can reuse the injected dependency.
        _context = context;
        // Store `notificationService` in `_notificationService` so later request handlers can reuse the injected dependency.
        _notificationService = notificationService;
    }

    // Purpose:
    // Retrieves booking reschedule requests for administrator review, with
    // optional status filtering and pagination.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/booking-reschedule-requests
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - status (BookingRescheduleRequestStatus?): Optional status value used to
    // limit the returned records.
    // - pageNumber (int): One-based page number requested by the API caller.
    // - pageSize (int): Maximum number of records to include in the returned page.
    //
    // Process:
    // 1. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    [HttpGet]
    public async Task<
        ActionResult<
            ApiResponse<PagedResult<BookingRescheduleRequestResponse>>
        >
    > GetRescheduleRequests(
        [FromQuery] BookingRescheduleRequestStatus? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10
    )
    {
        // Clamp the requested page number to at least 1 so pagination cannot use a negative or zero offset.
        pageNumber = Math.Max(pageNumber, 1);
        // Limit the requested page size to the supported range so one request cannot load an excessive result set.
        pageSize = Math.Clamp(pageSize, 1, 50);

        // Build the base Entity Framework query, including related records required by the response.
        var query = GetRequestQuery();

        // Evaluate the next business or validation condition before continuing the workflow.
        if (status.HasValue)
        {
            // Apply the optional filter to the reusable Entity Framework query before counting and paging the results.
            query = query.Where(request =>
                request.Status == status.Value
            );
        }

        // Count the filtered records before paging so the frontend can calculate the total number of pages.
        var totalCount = await query.CountAsync();

        // Calculate or resolve `requests` for use by the remaining workflow steps.
        var requests = await query
            .OrderByDescending(request => request.UpdatedAt)
            .ThenByDescending(request => request.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Build a new `PagedResult<BookingRescheduleRequestResponse>` from the validated values required by this workflow.
        var result = new PagedResult<BookingRescheduleRequestResponse>
        {
            Items = requests.Select(ToResponse).ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<
                PagedResult<BookingRescheduleRequestResponse>
            >.SuccessResponse(
                result,
                "Reschedule requests retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Approves a pending reschedule request, moves the linked booking to the
    // requested date and time, records the administrator decision, and notifies
    // the customer.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - PUT /api/admin/booking-reschedule-requests/{requestId:guid}/approve
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - requestId (Guid): Unique identifier of the booking reschedule request
    // being reviewed.
    // - request (AdminRescheduleDecisionRequest): Validated request DTO populated
    // from the submitted JSON request body.
    //
    // Process:
    // 1. Resolves the authenticated administrator or user ID from JWT claims
    // before performing an attributable or user-specific operation.
    // 2. Queues or sends the required notification by calling
    // `_notificationService.Queue` as part of the same business workflow.
    // 3. Queries or updates the `BookingRescheduleRequests` data through Entity
    // Framework Core.
    // 4. Persists the validated entity changes to PostgreSQL only after all
    // preceding checks pass.
    // 5. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 400 when submitted data or the current workflow state is invalid.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    // - HTTP 401 when the authenticated user cannot be resolved from the JWT
    // claims.
    // - HTTP 404 when the requested record does not exist.
    //
    // Failure handling:
    // - Missing authenticated user claims produce HTTP 401 before protected data
    // is changed.
    // - Missing target records produce HTTP 404 through the controller's shared
    // not-found helper.
    [HttpPut("{requestId:guid}/approve")]
    public async Task<
        ActionResult<ApiResponse<BookingRescheduleRequestResponse>>
    > ApproveRequest(
        Guid requestId,
        [FromBody] AdminRescheduleDecisionRequest request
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

        // Load the required record and related navigation data from PostgreSQL through Entity Framework Core.
        var rescheduleRequest = await _context.BookingRescheduleRequests
            .Include(existingRequest => existingRequest.Booking)
            .FirstOrDefaultAsync(existingRequest =>
                existingRequest.BookingRescheduleRequestId == requestId
            );

        // Stop the workflow when the required record or value could not be found.
        if (rescheduleRequest is null)
        {
            // Return HTTP 404 using the controller's standardized not-found response.
            return RescheduleRequestNotFoundResponse();
        }

        // Evaluate the next business or validation condition before continuing the workflow.
        if (rescheduleRequest.Status != BookingRescheduleRequestStatus.Pending)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return Conflict(new ApiErrorResponse
            {
                Code = "RESCHEDULE_REQUEST_ALREADY_DECIDED",
                Message = "This reschedule request has already been decided.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Evaluate the next business or validation condition before continuing the workflow.
        if (rescheduleRequest.RequestedAppointmentAt <= DateTimeOffset.UtcNow)
        {
            // Return HTTP 400 with a safe explanation of the invalid request or workflow state.
            return BadRequest(new ApiErrorResponse
            {
                Code = "REQUESTED_APPOINTMENT_EXPIRED",
                Message = "The requested appointment date and time is no longer valid.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Calculate or resolve `booking` for use by the remaining workflow steps.
        var booking = rescheduleRequest.Booking;

        // Evaluate the next business or validation condition before continuing the workflow.
        if (booking.Status != BookingStatus.Pending &&
            booking.Status != BookingStatus.Confirmed)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return Conflict(new ApiErrorResponse
            {
                Code = "BOOKING_CANNOT_BE_RESCHEDULED",
                Message = "This booking can no longer be rescheduled.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Apply the customer-requested appointment date and time to the booking request state.
        booking.RequestedAppointmentAt =
            rescheduleRequest.RequestedAppointmentAt;

        // Evaluate the next business or validation condition before continuing the workflow.
        if (booking.Status == BookingStatus.Confirmed)
        {
            // Move the confirmed booking schedule to the administrator-approved appointment time.
            booking.ScheduledAppointmentAt =
                rescheduleRequest.RequestedAppointmentAt;
        }

        // Refresh the modification timestamp for audit and concurrency purposes.
        booking.UpdatedAt = DateTimeOffset.UtcNow;

        // Update the workflow status so the persisted record reflects the completed decision.
        rescheduleRequest.Status =
            BookingRescheduleRequestStatus.Approved;

        // Store the administrator notes explaining the approval or rejection decision.
        rescheduleRequest.AdminDecisionNotes =
            NormalizeOptionalValue(request.AdminDecisionNotes);

        // Attribute the reschedule decision to the authenticated administrator.
        rescheduleRequest.DecidedByAdminUserId = adminUserId;
        // Record when the administrator approved or rejected the reschedule request.
        rescheduleRequest.DecidedAt = DateTimeOffset.UtcNow;
        // Refresh the modification timestamp for audit and concurrency purposes.
        rescheduleRequest.UpdatedAt = DateTimeOffset.UtcNow;

        // Queue the customer or staff notification through `_notificationService.Queue` as part of this workflow.
        _notificationService.Queue(
            rescheduleRequest.RequestedByCustomerUserId,
            NotificationType.RescheduleRequestDecision,
            "Reschedule request approved",
            $"Your booking {booking.BookingReference} has been rescheduled to " +
            $"{rescheduleRequest.RequestedAppointmentAt.ToAutoCareTime():ddd, dd MMM yyyy HH:mm zzz}.",
            NotificationRelatedEntityType.RescheduleRequest,
            rescheduleRequest.BookingRescheduleRequestId
        );

        // Persist all validated pending entity changes to PostgreSQL.
        await _context.SaveChangesAsync();

        // Calculate or resolve `updatedRequest` for use by the remaining workflow steps.
        var updatedRequest = await GetRequestQuery()
            .FirstAsync(existingRequest =>
                existingRequest.BookingRescheduleRequestId == requestId
            );

        // Map internal entities into API response DTOs so persistence-only data is not exposed.
        return Ok(
            ApiResponse<BookingRescheduleRequestResponse>.SuccessResponse(
                ToResponse(updatedRequest),
                "Reschedule request approved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Rejects a pending reschedule request, records the administrator decision and
    // notes, preserves the existing booking schedule, and notifies the customer.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - PUT /api/admin/booking-reschedule-requests/{requestId:guid}/reject
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - requestId (Guid): Unique identifier of the booking reschedule request
    // being reviewed.
    // - request (AdminRescheduleDecisionRequest): Validated request DTO populated
    // from the submitted JSON request body.
    //
    // Process:
    // 1. Resolves the authenticated administrator or user ID from JWT claims
    // before performing an attributable or user-specific operation.
    // 2. Queues or sends the required notification by calling
    // `_notificationService.Queue` as part of the same business workflow.
    // 3. Queries or updates the `BookingRescheduleRequests` data through Entity
    // Framework Core.
    // 4. Persists the validated entity changes to PostgreSQL only after all
    // preceding checks pass.
    // 5. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 400 when submitted data or the current workflow state is invalid.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    // - HTTP 401 when the authenticated user cannot be resolved from the JWT
    // claims.
    // - HTTP 404 when the requested record does not exist.
    //
    // Failure handling:
    // - Missing authenticated user claims produce HTTP 401 before protected data
    // is changed.
    // - Missing target records produce HTTP 404 through the controller's shared
    // not-found helper.
    [HttpPut("{requestId:guid}/reject")]
    public async Task<
        ActionResult<ApiResponse<BookingRescheduleRequestResponse>>
    > RejectRequest(
        Guid requestId,
        [FromBody] AdminRescheduleDecisionRequest request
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

        // Calculate or resolve `decisionNotes` for use by the remaining workflow steps.
        var decisionNotes =
            NormalizeOptionalValue(request.AdminDecisionNotes);

        // Reject the request when the required identity or text value is missing or blank.
        if (string.IsNullOrWhiteSpace(decisionNotes))
        {
            // Return HTTP 400 with a safe explanation of the invalid request or workflow state.
            return BadRequest(new ApiErrorResponse
            {
                Code = "REJECTION_REASON_REQUIRED",
                Message = "A rejection reason is required.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Load the required record and related navigation data from PostgreSQL through Entity Framework Core.
        var rescheduleRequest = await _context.BookingRescheduleRequests
            .Include(existingRequest => existingRequest.Booking)
            .FirstOrDefaultAsync(existingRequest =>
                existingRequest.BookingRescheduleRequestId == requestId
            );

        // Stop the workflow when the required record or value could not be found.
        if (rescheduleRequest is null)
        {
            // Return HTTP 404 using the controller's standardized not-found response.
            return RescheduleRequestNotFoundResponse();
        }

        // Evaluate the next business or validation condition before continuing the workflow.
        if (rescheduleRequest.Status != BookingRescheduleRequestStatus.Pending)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return Conflict(new ApiErrorResponse
            {
                Code = "RESCHEDULE_REQUEST_ALREADY_DECIDED",
                Message = "This reschedule request has already been decided.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Update the workflow status so the persisted record reflects the completed decision.
        rescheduleRequest.Status =
            BookingRescheduleRequestStatus.Rejected;

        // Store the administrator notes explaining the approval or rejection decision.
        rescheduleRequest.AdminDecisionNotes = decisionNotes;
        // Attribute the reschedule decision to the authenticated administrator.
        rescheduleRequest.DecidedByAdminUserId = adminUserId;
        // Record when the administrator approved or rejected the reschedule request.
        rescheduleRequest.DecidedAt = DateTimeOffset.UtcNow;
        // Refresh the modification timestamp for audit and concurrency purposes.
        rescheduleRequest.UpdatedAt = DateTimeOffset.UtcNow;

        // Queue the customer or staff notification through `_notificationService.Queue` as part of this workflow.
        _notificationService.Queue(
            rescheduleRequest.RequestedByCustomerUserId,
            NotificationType.RescheduleRequestDecision,
            "Reschedule request rejected",
            $"Your reschedule request for booking {rescheduleRequest.BookingId} " +
            $"was rejected. Reason: {decisionNotes}",
            NotificationRelatedEntityType.RescheduleRequest,
            rescheduleRequest.BookingRescheduleRequestId
        );

        // Persist all validated pending entity changes to PostgreSQL.
        await _context.SaveChangesAsync();

        // Calculate or resolve `updatedRequest` for use by the remaining workflow steps.
        var updatedRequest = await GetRequestQuery()
            .FirstAsync(existingRequest =>
                existingRequest.BookingRescheduleRequestId == requestId
            );

        // Map internal entities into API response DTOs so persistence-only data is not exposed.
        return Ok(
            ApiResponse<BookingRescheduleRequestResponse>.SuccessResponse(
                ToResponse(updatedRequest),
                "Reschedule request rejected successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves the requested booking reschedule request and its related data,
    // returning a controlled not-found result when no matching record exists.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (3 call sites).
    //
    // Process:
    // 1. Queries or updates the `BookingRescheduleRequests` data through Entity
    // Framework Core.
    //
    // Returns:
    // - A reusable Entity Framework query containing the related data required by
    // the calling endpoint.
    private IQueryable<BookingRescheduleRequest> GetRequestQuery()
    {
        // Return the completed helper or endpoint result to the calling code.
        return _context.BookingRescheduleRequests
            .AsNoTracking()
            .Include(request => request.Booking)
                .ThenInclude(booking => booking.Vehicle)
            .Include(request => request.Booking)
                .ThenInclude(booking => booking.CustomerUser)
            .Include(request => request.RequestedByCustomerUser)
            .Include(request => request.DecidedByAdminUser);
    }

    // Purpose:
    // Retrieves the requested booking reschedule request and its related data,
    // returning a controlled not-found result when no matching record exists.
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
    // Builds a consistent API error response for the reschedule request not found
    // condition so every calling endpoint returns the same status, code, message,
    // and trace identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (2 call sites).
    //
    // Process:
    // 1. Translates the supplied failure or error information into a stable HTTP
    // status and `ApiErrorResponse` payload.
    //
    // Returns:
    // - HTTP 404 when the requested record does not exist.
    private NotFoundObjectResult RescheduleRequestNotFoundResponse()
    {
        // Return HTTP 404 using the controller's standardized not-found response.
        return NotFound(new ApiErrorResponse
        {
            Code = "RESCHEDULE_REQUEST_NOT_FOUND",
            Message = "Reschedule request not found.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Normalizes optional user-entered text by trimming surrounding whitespace and
    // converting blank values to null before comparison or persistence.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (2 call sites).
    //
    // Inputs:
    // - value (string?): Optional text value that will be normalized before
    // persistence or comparison.
    //
    // Process:
    // 1. Checks for null or whitespace, trims meaningful text, and returns null
    // for an empty result.
    //
    // Returns:
    // - Trimmed text when a meaningful value exists; otherwise null.
    private static string? NormalizeOptionalValue(string? value)
    {
        // Return the completed helper or endpoint result to the calling code.
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    // Purpose:
    // Builds a consistent API error response for the to condition so every calling
    // endpoint returns the same status, code, message, and trace identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (2 call sites).
    //
    // Inputs:
    // - request (BookingRescheduleRequest): Validated request DTO populated from
    // the submitted JSON request body.
    //
    // Process:
    // 1. Translates the supplied failure or error information into a stable HTTP
    // status and `ApiErrorResponse` payload.
    //
    // Returns:
    // - A newly constructed value used by the calling workflow.
    private static BookingRescheduleRequestResponse ToResponse(
        BookingRescheduleRequest request
    )
    {
        // Return the completed helper or endpoint result to the calling code.
        return new BookingRescheduleRequestResponse
        {
            BookingRescheduleRequestId =
                request.BookingRescheduleRequestId,

            BookingId = request.BookingId,

            BookingReference =
                request.Booking?.BookingReference ?? string.Empty,

            VehicleRegistrationNumber =
                request.Booking?.Vehicle?.RegistrationNumber ?? string.Empty,

            CustomerFullName =
                request.RequestedByCustomerUser?.FullName ??
                request.Booking?.CustomerUser?.FullName ??
                string.Empty,

            CustomerEmail =
                request.RequestedByCustomerUser?.Email ??
                request.Booking?.CustomerUser?.Email ??
                string.Empty,

            RequestedAppointmentAt = request.RequestedAppointmentAt,
            CustomerReason = request.CustomerReason,
            Status = request.Status,
            AdminDecisionNotes = request.AdminDecisionNotes,

            DecidedByAdminFullName =
                request.DecidedByAdminUser?.FullName,

            DecidedAt = request.DecidedAt,
            CancelledAt = request.CancelledAt,
            CreatedAt = request.CreatedAt,
            UpdatedAt = request.UpdatedAt
        };
    }
}
