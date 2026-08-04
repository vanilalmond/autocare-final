using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.Data;
using AutoCare.DTOs.Feedback;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles feedback HTTP requests under /api/feedback. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Access is restricted by the controller authorization policy (AppRoles.Customer).
[ApiController]
[Route("api/feedback")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Customer
)]
public class FeedbackApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    // Purpose:
    // Initializes FeedbackApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates FeedbackApiController.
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
    public FeedbackApiController(ApplicationDbContext context)
    {
        // Step: Retain the context dependency so later controller operations can use it through dependency injection.
        _context = context;
    }

    // Purpose:
    // Retrieves feedback belonging to the currently authenticated user while enforcing account-level data isolation.
    //
    // Called by:
    // The GET /api/feedback endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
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
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<FeedbackResponse>>>>
        GetMyFeedback()
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Execute the query and materialize the matching records.
        var feedbacks = await _context.ServiceFeedbacks
            .AsNoTracking()
            .Include(feedback => feedback.Booking)
                .ThenInclude(booking => booking.Vehicle)
            .Include(feedback => feedback.CustomerUser)
            .Where(feedback => feedback.CustomerUserId == customerUserId)
            .OrderByDescending(feedback => feedback.CreatedAt)
            .ToListAsync();

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<List<FeedbackResponse>>.SuccessResponse(
                feedbacks.Select(ToResponse).ToList(),
                "Feedback retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Creates feedback after validating the request, authenticated user, ownership rules, and applicable business constraints.
    //
    // Called by:
    // The POST /api/feedback/booking/{bookingId:guid} endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - bookingId: The unique identifier used to locate or scope the relevant booking record.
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
    // - HTTP 201 when that outcome applies.
    // - HTTP 400 when that outcome applies.
    // - HTTP 404 when that outcome applies.
    // - HTTP 409 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    // - Submitted data is missing, malformed, or violates a validation rule.
    // - The requested state change conflicts with current data or another request updated the record first.
    [HttpPost("booking/{bookingId:guid}")]
    public async Task<ActionResult<ApiResponse<FeedbackResponse>>> CreateFeedback(
        Guid bookingId,
        [FromBody] CreateFeedbackRequest request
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
        var booking = await _context.ServiceBookings
            .Include(existingBooking => existingBooking.Vehicle)
            .Include(existingBooking => existingBooking.Feedback)
            .FirstOrDefaultAsync(existingBooking =>
                existingBooking.BookingId == bookingId &&
                existingBooking.CustomerUserId == customerUserId
            );

        // Step: Stop when the required record or value could not be found.
        if (booking is null)
        {
            return NotFound(new ApiErrorResponse
            {
                Code = "BOOKING_NOT_FOUND",
                Message = "Booking not found.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Step: Enforce the allowed status and state-transition rules.
        if (booking.Status != BookingStatus.Completed)
        {
            return BadRequest(new ApiErrorResponse
            {
                Code = "BOOKING_NOT_COMPLETED",
                Message = "Feedback can only be submitted for a completed booking.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Step: Handle the existing value to prevent duplicate or conflicting work.
        if (booking.Feedback is not null)
        {
            return Conflict(new ApiErrorResponse
            {
                Code = "FEEDBACK_ALREADY_EXISTS",
                Message = "Feedback has already been submitted for this booking.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Step: Create the new object using the validated data required by this operation.
        var feedback = new ServiceFeedback
        {
            BookingId = booking.BookingId,
            CustomerUserId = customerUserId,
            Rating = request.Rating,
            Comments = NormalizeOptionalValue(request.Comments)
        };

        // Step: Stage the entity change in the current database context.
        _context.ServiceFeedbacks.Add(feedback);

        // Step: Persist the validated changes to the database.
        await _context.SaveChangesAsync();

        feedback.Booking = booking;

        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return CreatedAtAction(
            nameof(GetMyFeedback),
            null,
            ApiResponse<FeedbackResponse>.SuccessResponse(
                ToResponse(feedback),
                "Feedback submitted successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Updates feedback after validating ownership, submitted values, and the allowed business-state transition.
    //
    // Called by:
    // The PUT /api/feedback/{feedbackId:guid} endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - feedbackId: The unique identifier used to locate or scope the relevant feedback record.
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
    // - HTTP 404 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpPut("{feedbackId:guid}")]
    public async Task<ActionResult<ApiResponse<FeedbackResponse>>> UpdateFeedback(
        Guid feedbackId,
        [FromBody] UpdateFeedbackRequest request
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
        var feedback = await _context.ServiceFeedbacks
            .Include(existingFeedback => existingFeedback.Booking)
                .ThenInclude(booking => booking.Vehicle)
            .Include(existingFeedback => existingFeedback.CustomerUser)
            .FirstOrDefaultAsync(existingFeedback =>
                existingFeedback.ServiceFeedbackId == feedbackId &&
                existingFeedback.CustomerUserId == customerUserId
            );

        // Step: Stop when the required record or value could not be found.
        if (feedback is null)
        {
            return NotFound(new ApiErrorResponse
            {
                Code = "FEEDBACK_NOT_FOUND",
                Message = "Feedback not found.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        feedback.Rating = request.Rating;
        // Step: Normalize and constrain the supplied values before using them.
        feedback.Comments = NormalizeOptionalValue(request.Comments);
        // Step: Apply the validated state change and record its associated details or timestamp.
        feedback.UpdatedAt = DateTimeOffset.UtcNow;

        // Step: Persist the validated changes to the database.
        await _context.SaveChangesAsync();

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<FeedbackResponse>.SuccessResponse(
                ToResponse(feedback),
                "Feedback updated successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Reads the current authenticated user identifier from the claims stored in the JWT access token.
    //
    // Called by:
    // Other methods in FeedbackApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Other methods in FeedbackApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Trims an optional text value and converts blank input to null so downstream comparisons and persistence remain consistent.
    //
    // Called by:
    // Other methods in FeedbackApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Other methods in FeedbackApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - feedback: The feedback value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A FeedbackResponse used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private static FeedbackResponse ToResponse(ServiceFeedback feedback)
    {
        // Step: Return the completed result object to the caller.
        return new FeedbackResponse
        {
            ServiceFeedbackId = feedback.ServiceFeedbackId,
            BookingId = feedback.BookingId,
            BookingReference = feedback.Booking?.BookingReference ?? string.Empty,
            VehicleRegistrationNumber =
                feedback.Booking?.Vehicle?.RegistrationNumber ?? string.Empty,
            CustomerFullName =
                feedback.CustomerUser?.FullName ?? string.Empty,
            Rating = feedback.Rating,
            Comments = feedback.Comments,
            CreatedAt = feedback.CreatedAt,
            UpdatedAt = feedback.UpdatedAt
        };
    }
}
