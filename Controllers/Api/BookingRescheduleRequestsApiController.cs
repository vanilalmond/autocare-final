using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.RescheduleRequests;
using AutoCare.Models;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles booking reschedule requests HTTP requests under /api/bookings. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Access is restricted by the controller authorization policy (AppRoles.Customer).
[ApiController]
[Route("api/bookings")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Customer
)]
public class BookingRescheduleRequestsApiController : ControllerBase
{
    private readonly ICustomerBookingRescheduleService
        _rescheduleService;

    // Purpose:
    // Initializes BookingRescheduleRequestsApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates BookingRescheduleRequestsApiController.
    //
    // Inputs:
    // - rescheduleService: The injected application abstraction responsible for its related workflow or external integration.
    //
    // Process:
    // 1. Stores the dependencies supplied by ASP.NET Core dependency injection so later request handlers can reuse them.
    //
    // Returns:
    // - A fully initialized controller instance ready to process requests.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    public BookingRescheduleRequestsApiController(
        ICustomerBookingRescheduleService rescheduleService
    )
    {
        // Step: Retain the reschedule service dependency so later controller operations can use it through dependency injection.
        _rescheduleService = rescheduleService;
    }

    // Purpose:
    // Retrieves reschedule requests belonging to the currently authenticated user while enforcing account-level data isolation.
    //
    // Called by:
    // The GET /api/bookings/reschedule-requests endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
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
    [HttpGet("reschedule-requests")]
    public async Task<
        ActionResult<ApiResponse<List<BookingRescheduleRequestResponse>>>
    > GetMyRescheduleRequests()
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the get my requests operation to reschedule service, which owns the related business rules.
        var requests = await _rescheduleService.GetMyRequestsAsync(
            customerUserId,
            HttpContext.RequestAborted
        );

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<
                List<BookingRescheduleRequestResponse>
            >.SuccessResponse(
                requests.Select(ToResponse).ToList(),
                "Reschedule requests retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Creates reschedule request after validating the request, authenticated user, ownership rules, and applicable business constraints.
    //
    // Called by:
    // The POST /api/bookings/{bookingId:guid}/reschedule-requests endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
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
    // - HTTP 409 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - The requested state change conflicts with current data or another request updated the record first.
    // - The database rejects or cannot persist the requested change.
    [HttpPost("{bookingId:guid}/reschedule-requests")]
    public async Task<
        ActionResult<ApiResponse<BookingRescheduleRequestResponse>>
    > CreateRescheduleRequest(
        Guid bookingId,
        [FromBody] CreateBookingRescheduleRequest request
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Run the main operation inside structured error handling.
        try
        {
            // Step: Delegate the create operation to reschedule service, which owns the related business rules.
            var result = await _rescheduleService.CreateAsync(
                bookingId,
                customerUserId,
                request,
                HttpContext.RequestAborted
            );

            // Step: Handle the failed operation result before returning a success response.
            if (!result.Succeeded)
            {
                return RescheduleFailureResponse(result.Failure);
            }

            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<
                    BookingRescheduleRequestResponse
                >.SuccessResponse(
                    ToResponse(result.RescheduleRequest!),
                    "Reschedule request submitted successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateException)
        {
            return Conflict(new ApiErrorResponse
            {
                Code = "RESCHEDULE_REQUEST_SAVE_CONFLICT",
                Message =
                    "The reschedule request could not be saved. Please try again.",
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }

    // Purpose:
    // Cancels reschedule request after confirming ownership and verifying that the current state still permits cancellation.
    //
    // Called by:
    // The PUT /api/bookings/reschedule-requests/{requestId:guid}/cancel endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - requestId: The unique identifier used to locate or scope the relevant request record.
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
    // - HTTP 409 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - The requested state change conflicts with current data or another request updated the record first.
    // - The database rejects or cannot persist the requested change.
    [HttpPut("reschedule-requests/{requestId:guid}/cancel")]
    public async Task<
        ActionResult<ApiResponse<BookingRescheduleRequestResponse>>
    > CancelRescheduleRequest(Guid requestId)
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Run the main operation inside structured error handling.
        try
        {
            // Step: Delegate the cancel operation to reschedule service, which owns the related business rules.
            var result = await _rescheduleService.CancelAsync(
                requestId,
                customerUserId,
                HttpContext.RequestAborted
            );

            // Step: Handle the failed operation result before returning a success response.
            if (!result.Succeeded)
            {
                return RescheduleFailureResponse(result.Failure);
            }

            return Ok(
                ApiResponse<
                    BookingRescheduleRequestResponse
                >.SuccessResponse(
                    ToResponse(result.RescheduleRequest!),
                    "Reschedule request cancelled successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateException)
        {
            return Conflict(new ApiErrorResponse
            {
                Code = "RESCHEDULE_REQUEST_SAVE_CONFLICT",
                Message =
                    "The reschedule request could not be cancelled. Please try again.",
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }

    // Purpose:
    // Reads the current authenticated user identifier from the claims stored in the JWT access token.
    //
    // Called by:
    // Other methods in BookingRescheduleRequestsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Other methods in BookingRescheduleRequestsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Maps internal application data into reschedule failure so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in BookingRescheduleRequestsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - failure: The failure value supplied by model binding or the calling method.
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
    private ObjectResult RescheduleFailureResponse(
        CustomerBookingRescheduleFailure failure
    )
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return failure switch
        {
            CustomerBookingRescheduleFailure.BookingNotFound =>
                NotFound(new ApiErrorResponse
                {
                    Code = "BOOKING_NOT_FOUND",
                    Message = "Booking not found.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerBookingRescheduleFailure
                .InvalidRequestedAppointment =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_REQUESTED_APPOINTMENT",
                    Message =
                        "The requested appointment date and time must be in the future.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerBookingRescheduleFailure
                .BookingCannotBeRescheduled =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "BOOKING_CANNOT_BE_RESCHEDULED",
                    Message =
                        "Only pending or confirmed bookings can be rescheduled.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerBookingRescheduleFailure
                .SameAppointmentRequested =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "SAME_APPOINTMENT_REQUESTED",
                    Message =
                        "Choose a different appointment date and time.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerBookingRescheduleFailure
                .PendingRescheduleRequestExists =>
                Conflict(new ApiErrorResponse
                {
                    Code = "PENDING_RESCHEDULE_REQUEST_EXISTS",
                    Message =
                        "A reschedule request is already pending for this booking.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerBookingRescheduleFailure
                .RescheduleRequestNotFound =>
                NotFound(new ApiErrorResponse
                {
                    Code = "RESCHEDULE_REQUEST_NOT_FOUND",
                    Message = "Reschedule request not found.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerBookingRescheduleFailure
                .RescheduleRequestCannotBeCancelled =>
                Conflict(new ApiErrorResponse
                {
                    Code = "RESCHEDULE_REQUEST_CANNOT_BE_CANCELLED",
                    Message =
                        "Only pending reschedule requests can be cancelled.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "RESCHEDULE_REQUEST_OPERATION_FAILED",
                    Message =
                        "The reschedule request operation could not be completed.",
                    TraceId = HttpContext.TraceIdentifier
                }
            )
        };
    }

    // Purpose:
    // Maps internal application data into to response so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in BookingRescheduleRequestsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - request: The request DTO containing the values submitted by the API caller.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A BookingRescheduleRequestResponse used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private static BookingRescheduleRequestResponse ToResponse(
        BookingRescheduleRequest request
    )
    {
        // Step: Return the completed result object to the caller.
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
