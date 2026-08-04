using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.Data;
using AutoCare.DTOs.Feedback;
using AutoCare.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles manager feedback HTTP requests under /api/manager/feedback. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Access is restricted by the controller authorization policy (AppRoles.Manager).
[ApiController]
[Route("api/manager/feedback")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Manager
)]
public class ManagerFeedbackApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    // Purpose:
    // Initializes ManagerFeedbackApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates ManagerFeedbackApiController.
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
    public ManagerFeedbackApiController(ApplicationDbContext context)
    {
        // Step: Retain the context dependency so later controller operations can use it through dependency injection.
        _context = context;
    }

    // Purpose:
    // Retrieves feedback required by the current workflow and returns a controlled result when the requested data is unavailable.
    //
    // Called by:
    // The GET /api/manager/feedback endpoint. The controller requires an authenticated JWT with role AppRoles.Manager.
    //
    // Inputs:
    // - rating: The rating value supplied by model binding or the calling method.
    // - pageNumber: A pagination value controlling which records are returned.
    // - pageSize: A pagination value controlling which records are returned.
    //
    // Process:
    // 1. Normalizes and validates submitted values before they reach persistence or external services.
    // 2. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    // 3. Maps internal entities or service results into DTOs defined by the public API contract.
    // 4. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    [HttpGet]
    public async Task<
        ActionResult<ApiResponse<PagedResult<FeedbackResponse>>>
    > GetFeedback(
        [FromQuery] int? rating,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10
    )
    {
        // Step: Normalize and constrain the supplied values before using them.
        pageNumber = Math.Max(pageNumber, 1);
        // Step: Normalize and constrain the supplied values before using them.
        pageSize = Math.Clamp(pageSize, 1, 50);

        // Step: Load the records and related data required by this operation.
        var query = _context.ServiceFeedbacks
            .AsNoTracking()
            .Include(feedback => feedback.Booking)
                .ThenInclude(booking => booking.Vehicle)
            .Include(feedback => feedback.CustomerUser)
            .AsQueryable();

        // Step: Apply the optional value or filter only when it was supplied.
        if (rating.HasValue)
        {
            // Step: Apply the supplied optional filters to the database query.
            query = query.Where(feedback => feedback.Rating == rating.Value);
        }

        // Step: Count the matching records for pagination or summary information.
        var totalCount = await query.CountAsync();

        // Step: Execute the query and materialize the matching records.
        var feedbacks = await query
            .OrderByDescending(feedback => feedback.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Step: Create the new object using the validated data required by this operation.
        var result = new PagedResult<FeedbackResponse>
        {
            Items = feedbacks.Select(ToResponse).ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<PagedResult<FeedbackResponse>>.SuccessResponse(
                result,
                "Feedback retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves feedback summary required by the current workflow and returns a controlled result when the requested data is unavailable.
    //
    // Called by:
    // The GET /api/manager/feedback/summary endpoint. The controller requires an authenticated JWT with role AppRoles.Manager.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    // 2. Maps internal entities or service results into DTOs defined by the public API contract.
    // 3. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    [HttpGet("summary")]
    public async Task<ActionResult<ApiResponse<FeedbackSummaryResponse>>>
        GetFeedbackSummary()
    {
        // Step: Count the matching records for pagination or summary information.
        var totalFeedbackCount = await _context.ServiceFeedbacks
            .AsNoTracking()
            .CountAsync();

        // Step: Load the records and related data required by this operation.
        var averageRating = await _context.ServiceFeedbacks
            .AsNoTracking()
            .AverageAsync(feedback => (decimal?)feedback.Rating) ?? 0m;

        // Step: Load the records and related data required by this operation.
        var groupedRatings = await _context.ServiceFeedbacks
            .AsNoTracking()
            .GroupBy(feedback => feedback.Rating)
            .Select(group => new RatingCountResponse
            {
                // Step: Execute the query and materialize the matching records.
                Rating = group.Key,
                Count = group.Count()
            })
            .ToListAsync();

        var distribution = Enumerable.Range(1, 5)
            .Select(rating => new RatingCountResponse
            {
                Rating = rating,
                Count = groupedRatings
                    .FirstOrDefault(item => item.Rating == rating)?.Count ?? 0
            })
            .OrderByDescending(item => item.Rating)
            .ToList();

        // Step: Execute the query and materialize the matching records.
        var recentFeedback = await _context.ServiceFeedbacks
            .AsNoTracking()
            .Include(feedback => feedback.Booking)
                .ThenInclude(booking => booking.Vehicle)
            .Include(feedback => feedback.CustomerUser)
            .OrderByDescending(feedback => feedback.CreatedAt)
            .Take(10)
            .ToListAsync();

        // Step: Create the new object using the validated data required by this operation.
        var response = new FeedbackSummaryResponse
        {
            TotalFeedbackCount = totalFeedbackCount,
            AverageRating = Math.Round(averageRating, 2),
            RatingDistribution = distribution,
            RecentFeedback = recentFeedback.Select(ToResponse).ToList()
        };

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<FeedbackSummaryResponse>.SuccessResponse(
                response,
                "Feedback summary retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Maps internal application data into to response so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in ManagerFeedbackApiController; this helper is not exposed as a separate HTTP endpoint.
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
