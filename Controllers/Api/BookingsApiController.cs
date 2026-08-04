using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.Bookings;
using AutoCare.Models;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles bookings HTTP requests under /api/bookings. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Access is restricted by the controller authorization policy (AppRoles.Customer).
[ApiController]
[Route("api/bookings")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Customer
)]
public class BookingsApiController : ControllerBase
{
    private readonly ICustomerBookingService _bookingService;

    // Purpose:
    // Initializes BookingsApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates BookingsApiController.
    //
    // Inputs:
    // - bookingService: The injected application abstraction responsible for its related workflow or external integration.
    //
    // Process:
    // 1. Stores the dependencies supplied by ASP.NET Core dependency injection so later request handlers can reuse them.
    //
    // Returns:
    // - A fully initialized controller instance ready to process requests.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    public BookingsApiController(
        ICustomerBookingService bookingService
    )
    {
        // Step: Retain the booking service dependency so later controller operations can use it through dependency injection.
        _bookingService = bookingService;
    }

    // Purpose:
    // Retrieves bookings belonging to the currently authenticated user while enforcing account-level data isolation.
    //
    // Called by:
    // The GET /api/bookings endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Delegates the main business operation to the relevant application service instead of placing domain logic in the controller.
    // 3. Maps internal entities or service results into DTOs defined by the public API contract.
    // 4. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<BookingResponse>>>>
        GetMyBookings()
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var userId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (userId is null)
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the get my bookings operation to booking service, which owns the related business rules.
        var bookings = await _bookingService.GetMyBookingsAsync(
            userId,
            HttpContext.RequestAborted
        );

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<List<BookingResponse>>.SuccessResponse(
                bookings.Select(ToResponse).ToList(),
                "Bookings retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves booking required by the current workflow and returns a controlled result when the requested data is unavailable.
    //
    // Called by:
    // The GET /api/bookings/{bookingId:guid} endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - bookingId: The unique identifier used to locate or scope the relevant booking record.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Delegates the main business operation to the relevant application service instead of placing domain logic in the controller.
    // 3. Maps internal entities or service results into DTOs defined by the public API contract.
    // 4. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpGet("{bookingId:guid}")]
    public async Task<ActionResult<ApiResponse<BookingResponse>>> GetBooking(
        Guid bookingId
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var userId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (userId is null)
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the get my booking operation to booking service, which owns the related business rules.
        var booking = await _bookingService.GetMyBookingAsync(
            bookingId,
            userId,
            HttpContext.RequestAborted
        );

        // Step: Stop when the required record or value could not be found.
        if (booking is null)
        {
            return BookingNotFoundResponse();
        }

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<BookingResponse>.SuccessResponse(
                ToResponse(booking),
                "Booking retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Creates booking after validating the request, authenticated user, ownership rules, and applicable business constraints.
    //
    // Called by:
    // The POST /api/bookings endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - request: The request DTO containing the values submitted by the API caller.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Delegates the main business operation to the relevant application service instead of placing domain logic in the controller.
    // 3. Maps internal entities or service results into DTOs defined by the public API contract.
    // 4. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 201 when that outcome applies.
    // - HTTP 409 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    // - The requested state change conflicts with current data or another request updated the record first.
    // - The database rejects or cannot persist the requested change.
    [HttpPost]
    public async Task<ActionResult<ApiResponse<BookingResponse>>> CreateBooking(
        [FromBody] CreateBookingRequest request
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var userId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (userId is null)
        {
            return UnauthorizedResponse();
        }

        // Step: Run the main operation inside structured error handling.
        try
        {
            // Step: Delegate the create operation to booking service, which owns the related business rules.
            var result = await _bookingService.CreateAsync(
                userId,
                request,
                HttpContext.RequestAborted
            );

            // Step: Handle the failed operation result before returning a success response.
            if (!result.Succeeded)
            {
                return BookingFailureResponse(result.Failure);
            }

            return CreatedAtAction(
                nameof(GetBooking),
                new { bookingId = result.Booking!.BookingId },
                ApiResponse<BookingResponse>.SuccessResponse(
                    ToResponse(result.Booking!),
                    "Booking created successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateException)
        {
            return Conflict(new ApiErrorResponse
            {
                Code = "BOOKING_SAVE_CONFLICT",
                Message =
                    "Booking data changed while the request was being processed. Please try again.",
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }

    // Purpose:
    // Cancels booking after confirming ownership and verifying that the current state still permits cancellation.
    //
    // Called by:
    // The PUT /api/bookings/{bookingId:guid}/cancel endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - bookingId: The unique identifier used to locate or scope the relevant booking record.
    // - request: The request DTO containing the values submitted by the API caller.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Delegates the main business operation to the relevant application service instead of placing domain logic in the controller.
    // 3. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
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
    // - The database rejects or cannot persist the requested change.
    [HttpPut("{bookingId:guid}/cancel")]
    public async Task<ActionResult<ApiResponse<Guid>>> CancelBooking(
        Guid bookingId,
        [FromBody] CancelBookingRequest request
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var userId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (userId is null)
        {
            return UnauthorizedResponse();
        }

        // Step: Run the main operation inside structured error handling.
        try
        {
            // Step: Delegate the cancel operation to booking service, which owns the related business rules.
            var result = await _bookingService.CancelAsync(
                bookingId,
                userId,
                request.CancellationReason,
                HttpContext.RequestAborted
            );

            // Step: Handle the failed operation result before returning a success response.
            if (!result.Succeeded)
            {
                return BookingFailureResponse(result.Failure);
            }

            return Ok(
                ApiResponse<Guid>.SuccessResponse(
                    result.Booking!.BookingId,
                    "Booking cancelled successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateException)
        {
            return Conflict(new ApiErrorResponse
            {
                Code = "BOOKING_SAVE_CONFLICT",
                Message =
                    "Booking data changed while the request was being processed. Please try again.",
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }

    // Purpose:
    // Reads the current authenticated user identifier from the claims stored in the JWT access token.
    //
    // Called by:
    // Other methods in BookingsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Other methods in BookingsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Maps internal application data into booking not found so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in BookingsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    private NotFoundObjectResult BookingNotFoundResponse()
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return NotFound(new ApiErrorResponse
        {
            Code = "BOOKING_NOT_FOUND",
            Message = "Booking not found.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Maps internal application data into booking failure so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in BookingsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    private ObjectResult BookingFailureResponse(
        CustomerBookingFailure failure
    )
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return failure switch
        {
            CustomerBookingFailure.BookingNotFound =>
                BookingNotFoundResponse(),

            CustomerBookingFailure.VehicleNotFound =>
                NotFound(new ApiErrorResponse
                {
                    Code = "VEHICLE_NOT_FOUND",
                    Message = "The selected vehicle was not found.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerBookingFailure.ServiceCentreRequired =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "SERVICE_CENTRE_REQUIRED",
                    Message = "A service centre must be selected.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerBookingFailure.InvalidServiceCentre =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_SERVICE_CENTRE",
                    Message = "The selected service centre is unavailable.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerBookingFailure.NoServiceSelected =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "SERVICE_SELECTION_REQUIRED",
                    Message = "Select at least one service type.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerBookingFailure.DuplicateServiceSelection =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "DUPLICATE_SERVICE_SELECTION",
                    Message =
                        "The same service type cannot be selected more than once.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerBookingFailure.InvalidServiceSelection =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_SERVICE_SELECTION",
                    Message =
                        "One or more selected service types are unavailable.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerBookingFailure.InvalidAppointmentTime =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_APPOINTMENT_TIME",
                    Message =
                        "The requested appointment time must be in the future.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerBookingFailure.InvalidCancellationReason =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_CANCELLATION_REASON",
                    Message =
                        "Provide a cancellation reason with at least 5 characters.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerBookingFailure.BookingCannotBeCancelled =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "BOOKING_CANNOT_BE_CANCELLED",
                    Message =
                        "Only pending or confirmed bookings can be cancelled.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "BOOKING_OPERATION_FAILED",
                    Message =
                        "The booking operation could not be completed.",
                    TraceId = HttpContext.TraceIdentifier
                }
            )
        };
    }

    // Purpose:
    // Combines the available service-centre address fields into one readable address string for API responses.
    //
    // Called by:
    // Other methods in BookingsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - serviceCentre: The service centre value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Normalizes and validates submitted values before they reach persistence or external services.
    // 2. Maps internal entities or service results into DTOs defined by the public API contract.
    //
    // Returns:
    // - A string? used by the calling controller method.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    private static string? BuildServiceCentreAddress(
        ServiceCentre? serviceCentre
    )
    {
        // Step: Stop when the required record or value could not be found.
        if (serviceCentre is null)
        {
            return null;
        }

        // Step: Create the new object using the validated data required by this operation.
        var addressParts = new[]
        {
            serviceCentre.AddressLine1,
            serviceCentre.AddressLine2,
            serviceCentre.PostalCode,
            serviceCentre.City,
            serviceCentre.State,
            serviceCentre.Country
        }
        .Where(value => !string.IsNullOrWhiteSpace(value))
        .Select(value => value!.Trim());

        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return string.Join(", ", addressParts);
    }

    // Purpose:
    // Maps internal application data into to response so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in BookingsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - booking: The booking value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Maps internal entities or service results into DTOs defined by the public API contract.
    //
    // Returns:
    // - A BookingResponse used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private static BookingResponse ToResponse(ServiceBooking booking)
    {
        var latestPendingRescheduleRequest = booking.RescheduleRequests
            .Where(request =>
                request.Status ==
                AutoCare.Models.Enums.BookingRescheduleRequestStatus.Pending
            )
            .OrderByDescending(request => request.UpdatedAt)
            .ThenByDescending(request => request.CreatedAt)
            .FirstOrDefault();

        var services = booking.BookingServiceItems
            .OrderBy(item => item.ServiceNameSnapshot)
            .Select(item => new BookingServiceItemResponse
            {
                BookingServiceItemId = item.BookingServiceItemId,
                ServiceTypeId = item.ServiceTypeId,
                ServiceCode = item.ServiceCodeSnapshot,
                ServiceName = item.ServiceNameSnapshot,
                BasePrice = item.BasePriceAtBooking,
                EstimatedDurationMinutes =
                    item.EstimatedDurationMinutesAtBooking
            })
            .ToList();

        // Step: Return the completed result object to the caller.
        return new BookingResponse
        {
            BookingId = booking.BookingId,
            BookingReference = booking.BookingReference,
            VehicleId = booking.VehicleId,
            VehicleRegistrationNumber =
                booking.Vehicle?.RegistrationNumber ?? string.Empty,
            ServiceCentreId = booking.ServiceCentreId,
            ServiceCentreName = booking.ServiceCentre?.Name,
            ServiceCentreCity = booking.ServiceCentre?.City,
            ServiceCentreAddress = BuildServiceCentreAddress(
                booking.ServiceCentre
            ),
            RequestedAppointmentAt = booking.RequestedAppointmentAt,
            ScheduledAppointmentAt = booking.ScheduledAppointmentAt,
            PendingRescheduleRequestId =
                latestPendingRescheduleRequest?.BookingRescheduleRequestId,
            PendingRescheduleAppointmentAt =
                latestPendingRescheduleRequest?.RequestedAppointmentAt,
            PendingRescheduleReason =
                latestPendingRescheduleRequest?.CustomerReason,
            Status = booking.Status,
            CustomerNotes = booking.CustomerNotes,
            AdminNotes = booking.AdminNotes,
            CancellationReason = booking.CancellationReason,
            CancelledAt = booking.CancelledAt,
            TotalEstimatedPrice = services.Sum(service => service.BasePrice),
            TotalEstimatedDurationMinutes = services.Sum(
                service => service.EstimatedDurationMinutes
            ),
            CreatedAt = booking.CreatedAt,
            Services = services
        };
    }
}
