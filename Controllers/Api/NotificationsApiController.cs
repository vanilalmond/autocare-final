using AutoCare.Common.Responses;
using AutoCare.Data;
using AutoCare.DTOs.Notifications;
using AutoCare.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles notifications HTTP requests under /api/notifications. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Access requires an authenticated caller.
[ApiController]
[Route("api/notifications")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class NotificationsApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    // Purpose:
    // Initializes NotificationsApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates NotificationsApiController.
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
    public NotificationsApiController(ApplicationDbContext context)
    {
        // Step: Retain the context dependency so later controller operations can use it through dependency injection.
        _context = context;
    }

    // Purpose:
    // Retrieves notifications belonging to the currently authenticated user while enforcing account-level data isolation.
    //
    // Called by:
    // The GET /api/notifications endpoint. The controller requires an authenticated caller.
    //
    // Inputs:
    // - isRead: An optional Boolean filter or requested state supplied by the caller.
    // - pageNumber: A pagination value controlling which records are returned.
    // - pageSize: A pagination value controlling which records are returned.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    // 4. Creates or publishes the related notification so affected users can see the workflow change.
    // 5. Maps internal entities or service results into DTOs defined by the public API contract.
    // 6. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    [HttpGet]
    public async Task<
        ActionResult<ApiResponse<PagedResult<NotificationResponse>>>
    > GetMyNotifications(
        [FromQuery] bool? isRead,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var currentUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Normalize and constrain the supplied values before using them.
        pageNumber = Math.Max(pageNumber, 1);
        // Step: Normalize and constrain the supplied values before using them.
        pageSize = Math.Clamp(pageSize, 1, 50);

        // Step: Load the records and related data required by this operation.
        var query = _context.InAppNotifications
            .AsNoTracking()
            .Where(notification =>
                notification.RecipientUserId == currentUserId
            )
            .AsQueryable();

        // Step: Apply the optional value or filter only when it was supplied.
        if (isRead.HasValue)
        {
            // Step: Apply the supplied optional filters to the database query.
            query = query.Where(notification =>
                notification.IsRead == isRead.Value
            );
        }

        // Step: Count the matching records for pagination or summary information.
        var totalCount = await query.CountAsync();

        // Step: Execute the query and materialize the matching records.
        var notifications = await query
            .OrderByDescending(notification => notification.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Step: Create the new object using the validated data required by this operation.
        var result = new PagedResult<NotificationResponse>
        {
            Items = notifications.Select(ToResponse).ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<
                PagedResult<NotificationResponse>
            >.SuccessResponse(
                result,
                "Notifications retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves unread count required by the current workflow and returns a controlled result when the requested data is unavailable.
    //
    // Called by:
    // The GET /api/notifications/unread-count endpoint. The controller requires an authenticated caller.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    // 4. Creates or publishes the related notification so affected users can see the workflow change.
    // 5. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    [HttpGet("unread-count")]
    public async Task<
        ActionResult<ApiResponse<UnreadNotificationCountResponse>>
    > GetUnreadCount()
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var currentUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Count the matching records for pagination or summary information.
        var unreadCount = await _context.InAppNotifications
            .AsNoTracking()
            .CountAsync(notification =>
                notification.RecipientUserId == currentUserId &&
                !notification.IsRead
            );

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<UnreadNotificationCountResponse>.SuccessResponse(
                new UnreadNotificationCountResponse
                {
                    UnreadCount = unreadCount
                },
                "Unread notification count retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Marks one notification as read after confirming that it belongs to the authenticated user.
    //
    // Called by:
    // The PUT /api/notifications/{notificationId:guid}/read endpoint. The controller requires an authenticated caller.
    //
    // Inputs:
    // - notificationId: The unique identifier used to locate or scope the relevant notification record.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    // 4. Persists the validated state changes to the database.
    // 5. Creates or publishes the related notification so affected users can see the workflow change.
    // 6. Maps internal entities or service results into DTOs defined by the public API contract.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpPut("{notificationId:guid}/read")]
    public async Task<ActionResult<ApiResponse<NotificationResponse>>>
        MarkAsRead(Guid notificationId)
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var currentUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Load the requested record and allow a missing result to be handled safely.
        var notification = await _context.InAppNotifications
            .FirstOrDefaultAsync(existingNotification =>
                existingNotification.InAppNotificationId ==
                    notificationId &&
                existingNotification.RecipientUserId == currentUserId
            );

        // Step: Stop when the required record or value could not be found.
        if (notification is null)
        {
            return NotificationNotFoundResponse();
        }

        // Step: Evaluate the relevant validation or business condition before continuing.
        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTimeOffset.UtcNow;

            // Step: Persist the validated changes to the database.
            await _context.SaveChangesAsync();
        }

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<NotificationResponse>.SuccessResponse(
                ToResponse(notification),
                "Notification marked as read.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Marks every unread notification belonging to the authenticated user as read in one operation.
    //
    // Called by:
    // The PUT /api/notifications/read-all endpoint. The controller requires an authenticated caller.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    // 4. Persists the validated state changes to the database.
    // 5. Creates or publishes the related notification so affected users can see the workflow change.
    // 6. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    [HttpPut("read-all")]
    public async Task<
        ActionResult<ApiResponse<UnreadNotificationCountResponse>>
    > MarkAllAsRead()
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var currentUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Execute the query and materialize the matching records.
        var unreadNotifications = await _context.InAppNotifications
            .Where(notification =>
                notification.RecipientUserId == currentUserId &&
                !notification.IsRead
            )
            .ToListAsync();

        // Step: Check the collection size before processing its contents.
        if (unreadNotifications.Count > 0)
        {
            var readAt = DateTimeOffset.UtcNow;

            // Step: Process each item in the collection and apply the required operation.
            foreach (var notification in unreadNotifications)
            {
                notification.IsRead = true;
                notification.ReadAt = readAt;
            }

            // Step: Persist the validated changes to the database.
            await _context.SaveChangesAsync();
        }

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<UnreadNotificationCountResponse>.SuccessResponse(
                new UnreadNotificationCountResponse
                {
                    UnreadCount = 0
                },
                "All notifications marked as read.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Reads the current authenticated user identifier from the claims stored in the JWT access token.
    //
    // Called by:
    // Other methods in NotificationsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Other methods in NotificationsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Maps internal application data into notification not found so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in NotificationsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Creates or publishes the related notification so affected users can see the workflow change.
    //
    // Returns:
    // - A NotFoundObjectResult used by the calling controller method.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    private NotFoundObjectResult NotificationNotFoundResponse()
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return NotFound(new ApiErrorResponse
        {
            Code = "NOTIFICATION_NOT_FOUND",
            Message = "Notification not found.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Maps internal application data into to response so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in NotificationsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - notification: The notification value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Creates or publishes the related notification so affected users can see the workflow change.
    //
    // Returns:
    // - A NotificationResponse used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private static NotificationResponse ToResponse(
        InAppNotification notification
    )
    {
        // Step: Return the completed result object to the caller.
        return new NotificationResponse
        {
            InAppNotificationId = notification.InAppNotificationId,
            NotificationType = notification.NotificationType,
            Title = notification.Title,
            Message = notification.Message,
            RelatedEntityType = notification.RelatedEntityType,
            RelatedEntityId = notification.RelatedEntityId,
            IsRead = notification.IsRead,
            ReadAt = notification.ReadAt,
            CreatedAt = notification.CreatedAt
        };
    }
}
