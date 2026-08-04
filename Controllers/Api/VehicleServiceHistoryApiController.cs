using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.Data;
using AutoCare.DTOs.ServiceHistory;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles vehicle service history HTTP requests under /api/vehicles. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Access is restricted by the controller authorization policy (AppRoles.Customer).
[ApiController]
[Route("api/vehicles")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Customer
)]
public class VehicleServiceHistoryApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    // Purpose:
    // Initializes VehicleServiceHistoryApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates VehicleServiceHistoryApiController.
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
    public VehicleServiceHistoryApiController(ApplicationDbContext context)
    {
        // Step: Retain the context dependency so later controller operations can use it through dependency injection.
        _context = context;
    }

    // Purpose:
    // Retrieves vehicle service history required by the current workflow and returns a controlled result when the requested data is unavailable.
    //
    // Called by:
    // The GET /api/vehicles/{vehicleId:guid}/service-history endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - vehicleId: The unique identifier used to locate or scope the relevant vehicle record.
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
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpGet("{vehicleId:guid}/service-history")]
    public async Task<
        ActionResult<ApiResponse<PagedResult<ServiceHistoryEntryResponse>>>
    > GetVehicleServiceHistory(
        Guid vehicleId,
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

        var vehicleExists = await VehicleBelongsToCustomerAsync(
            vehicleId,
            customerUserId
        );

        // Step: Prevent duplicate or conflicting records before making changes.
        if (!vehicleExists)
        {
            return VehicleNotFoundResponse();
        }

        var query = GetCompletedBookingQuery(vehicleId, customerUserId);

        // Step: Count the matching records for pagination or summary information.
        var totalCount = await query.CountAsync();

        // Step: Execute the query and materialize the matching records.
        var bookings = await query
            .OrderByDescending(booking => booking.UpdatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Step: Create the new object using the validated data required by this operation.
        var result = new PagedResult<ServiceHistoryEntryResponse>
        {
            Items = bookings.Select(ToHistoryEntryResponse).ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<
                PagedResult<ServiceHistoryEntryResponse>
            >.SuccessResponse(
                result,
                "Vehicle service history retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves vehicle service history detail required by the current workflow and returns a controlled result when the requested data is unavailable.
    //
    // Called by:
    // The GET /api/vehicles/{vehicleId:guid}/service-history/{bookingId:guid} endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - vehicleId: The unique identifier used to locate or scope the relevant vehicle record.
    // - bookingId: The unique identifier used to locate or scope the relevant booking record.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    // 4. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - HTTP 404 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpGet("{vehicleId:guid}/service-history/{bookingId:guid}")]
    public async Task<
        ActionResult<ApiResponse<ServiceHistoryDetailResponse>>
    > GetVehicleServiceHistoryDetail(
        Guid vehicleId,
        Guid bookingId
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        var vehicleExists = await VehicleBelongsToCustomerAsync(
            vehicleId,
            customerUserId
        );

        // Step: Prevent duplicate or conflicting records before making changes.
        if (!vehicleExists)
        {
            return VehicleNotFoundResponse();
        }

        // Step: Load the requested record and allow a missing result to be handled safely.
        var booking = await GetCompletedBookingQuery(
                vehicleId,
                customerUserId
            )
            .FirstOrDefaultAsync(existingBooking =>
                existingBooking.BookingId == bookingId
            );

        // Step: Stop when the required record or value could not be found.
        if (booking is null)
        {
            return NotFound(new ApiErrorResponse
            {
                Code = "SERVICE_HISTORY_NOT_FOUND",
                Message = "Completed service history record not found.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<ServiceHistoryDetailResponse>.SuccessResponse(
                ToHistoryDetailResponse(booking),
                "Service history details retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Builds the reusable Entity Framework query used to load completed bookings and their related service-history data.
    //
    // Called by:
    // Other methods in VehicleServiceHistoryApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - vehicleId: The unique identifier used to locate or scope the relevant vehicle record.
    // - customerUserId: The unique identifier used to locate or scope the relevant customer user record.
    //
    // Process:
    // 1. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    //
    // Returns:
    // - A IQueryable<ServiceBooking> used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private IQueryable<ServiceBooking> GetCompletedBookingQuery(
        Guid vehicleId,
        string customerUserId
    )
    {
        // Step: Load the records and related data required by this operation.
        return _context.ServiceBookings
            .AsNoTracking()
            .AsSplitQuery()
            .Include(booking => booking.Vehicle)
            .Include(booking => booking.BookingServiceItems)
            .Include(booking => booking.ProgressUpdates)
                .ThenInclude(update => update.MechanicUser)
            .Include(booking => booking.Invoice!)
                .ThenInclude(invoice => invoice.InvoiceLineItems)
            .Include(booking => booking.Feedback)
            .Include(booking => booking.AdditionalRepairRecommendations)
                .ThenInclude(recommendation => recommendation.Items)
            .Where(booking =>
                booking.VehicleId == vehicleId &&
                booking.CustomerUserId == customerUserId &&
                booking.Status == BookingStatus.Completed
            );
    }

    // Purpose:
    // Checks whether the requested vehicle belongs to the currently authenticated customer before exposing its service history.
    //
    // Called by:
    // Other methods in VehicleServiceHistoryApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - vehicleId: The unique identifier used to locate or scope the relevant vehicle record.
    // - customerUserId: The unique identifier used to locate or scope the relevant customer user record.
    //
    // Process:
    // 1. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    //
    // Returns:
    // - A Task<bool> used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private Task<bool> VehicleBelongsToCustomerAsync(
        Guid vehicleId,
        string customerUserId
    )
    {
        // Step: Check the database for an existing record that could conflict with this operation.
        return _context.Vehicles
            .AsNoTracking()
            .AnyAsync(vehicle =>
                vehicle.VehicleId == vehicleId &&
                vehicle.OwnerUserId == customerUserId
            );
    }

    // Purpose:
    // Reads the current authenticated user identifier from the claims stored in the JWT access token.
    //
    // Called by:
    // Other methods in VehicleServiceHistoryApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Other methods in VehicleServiceHistoryApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Other methods in VehicleServiceHistoryApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Maps internal application data into history entry so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in VehicleServiceHistoryApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - booking: The booking value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Maps internal entities or service results into DTOs defined by the public API contract.
    //
    // Returns:
    // - A ServiceHistoryEntryResponse used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private static ServiceHistoryEntryResponse ToHistoryEntryResponse(
        ServiceBooking booking
    )
    {
        var originalServiceTotal = booking.BookingServiceItems.Sum(
            item => item.BasePriceAtBooking
        );

        var approvedRepairItems = booking.AdditionalRepairRecommendations
            .Where(recommendation =>
                recommendation.Status ==
                AdditionalRepairRecommendationStatus.Approved
            )
            .SelectMany(recommendation => recommendation.Items)
            .ToList();

        var approvedRepairTotal = approvedRepairItems.Sum(
            item => item.EstimatedLineTotal
        );

        // Step: Return the completed result object to the caller.
        return new ServiceHistoryEntryResponse
        {
            BookingId = booking.BookingId,
            BookingReference = booking.BookingReference,
            VehicleRegistrationNumber =
                booking.Vehicle?.RegistrationNumber ?? string.Empty,
            AppointmentAt =
                booking.ScheduledAppointmentAt ??
                booking.RequestedAppointmentAt,
            CompletedAt = GetCompletedAt(booking),
            BookingStatus = booking.Status,
            OriginalServiceTotal = originalServiceTotal,
            ApprovedRepairTotal = approvedRepairTotal,
            TotalServiceAmount = originalServiceTotal + approvedRepairTotal,
            HasInvoice = booking.Invoice is not null,
            InvoiceStatus = booking.Invoice?.Status,
            HasFeedback = booking.Feedback is not null,
            FeedbackRating = booking.Feedback?.Rating,
            Services = booking.BookingServiceItems
                .OrderBy(item => item.ServiceNameSnapshot)
                .Select(ToServiceItemResponse)
                .ToList()
        };
    }

    // Purpose:
    // Maps internal application data into history detail so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in VehicleServiceHistoryApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - booking: The booking value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Maps internal entities or service results into DTOs defined by the public API contract.
    //
    // Returns:
    // - A ServiceHistoryDetailResponse used by the calling controller method.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    private static ServiceHistoryDetailResponse ToHistoryDetailResponse(
        ServiceBooking booking
    )
    {
        var summary = ToHistoryEntryResponse(booking);

        // Step: Return the completed result object to the caller.
        return new ServiceHistoryDetailResponse
        {
            BookingId = summary.BookingId,
            BookingReference = summary.BookingReference,
            VehicleRegistrationNumber = summary.VehicleRegistrationNumber,
            AppointmentAt = summary.AppointmentAt,
            CompletedAt = summary.CompletedAt,
            BookingStatus = summary.BookingStatus,
            OriginalServiceTotal = summary.OriginalServiceTotal,
            ApprovedRepairTotal = summary.ApprovedRepairTotal,
            TotalServiceAmount = summary.TotalServiceAmount,
            HasInvoice = summary.HasInvoice,
            InvoiceStatus = summary.InvoiceStatus,
            HasFeedback = summary.HasFeedback,
            FeedbackRating = summary.FeedbackRating,
            Services = summary.Services,

            CustomerNotes = booking.CustomerNotes,

            ApprovedAdditionalRepairs =
                booking.AdditionalRepairRecommendations
                    .Where(recommendation =>
                        recommendation.Status ==
                        AdditionalRepairRecommendationStatus.Approved
                    )
                    .OrderBy(recommendation => recommendation.CreatedAt)
                    .SelectMany(recommendation =>
                        recommendation.Items.Select(item =>
                            ToAdditionalRepairItemResponse(
                                recommendation,
                                item
                            )
                        )
                    )
                    .ToList(),

            ProgressUpdates = booking.ProgressUpdates
                .OrderBy(update => update.CreatedAt)
                .Select(ToProgressUpdateResponse)
                .ToList(),

            Invoice = booking.Invoice is null
                ? null
                : ToInvoiceResponse(booking.Invoice),

            Feedback = booking.Feedback is null
                ? null
                : ToFeedbackResponse(booking.Feedback)
        };
    }

    // Purpose:
    // Determines the most accurate completion timestamp available for a completed booking.
    //
    // Called by:
    // Other methods in VehicleServiceHistoryApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - booking: The booking value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A DateTimeOffset used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private static DateTimeOffset GetCompletedAt(ServiceBooking booking)
    {
        var completedProgressUpdate = booking.ProgressUpdates
            .Where(update => update.Status == BookingStatus.Completed)
            .OrderByDescending(update => update.CreatedAt)
            .FirstOrDefault();

        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return completedProgressUpdate?.CreatedAt ?? booking.UpdatedAt;
    }

    // Purpose:
    // Maps internal application data into service item so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in VehicleServiceHistoryApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - item: The item value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A ServiceHistoryServiceItemResponse used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private static ServiceHistoryServiceItemResponse ToServiceItemResponse(
        BookingServiceItem item
    )
    {
        // Step: Return the completed result object to the caller.
        return new ServiceHistoryServiceItemResponse
        {
            BookingServiceItemId = item.BookingServiceItemId,
            ServiceCode = item.ServiceCodeSnapshot,
            ServiceName = item.ServiceNameSnapshot,
            BasePrice = item.BasePriceAtBooking,
            EstimatedDurationMinutes =
                item.EstimatedDurationMinutesAtBooking
        };
    }

    // Purpose:
    // Maps internal application data into additional repair item so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in VehicleServiceHistoryApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - recommendation: The recommendation value supplied by model binding or the calling method.
    // - item: The item value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A ServiceHistoryAdditionalRepairItemResponse used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private static ServiceHistoryAdditionalRepairItemResponse
        ToAdditionalRepairItemResponse(
            AdditionalRepairRecommendation recommendation,
            AdditionalRepairRecommendationItem item
        )
    {
        // Step: Return the completed result object to the caller.
        return new ServiceHistoryAdditionalRepairItemResponse
        {
            AdditionalRepairRecommendationId =
                recommendation.AdditionalRepairRecommendationId,

            AdditionalRepairRecommendationItemId =
                item.AdditionalRepairRecommendationItemId,

            RecommendationTitle = recommendation.Title,
            ItemType = item.ItemType,
            Description = item.Description,
            Quantity = item.Quantity,
            UnitEstimatedPrice = item.UnitEstimatedPrice,
            EstimatedLineTotal = item.EstimatedLineTotal
        };
    }

    // Purpose:
    // Maps internal application data into progress update so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in VehicleServiceHistoryApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - update: The update value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A ServiceHistoryProgressUpdateResponse used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private static ServiceHistoryProgressUpdateResponse
        ToProgressUpdateResponse(ServiceProgressUpdate update)
    {
        // Step: Return the completed result object to the caller.
        return new ServiceHistoryProgressUpdateResponse
        {
            ServiceProgressUpdateId = update.ServiceProgressUpdateId,
            Status = update.Status,
            Notes = update.Notes,
            MechanicFullName =
                update.MechanicUser?.FullName ?? string.Empty,
            CreatedAt = update.CreatedAt
        };
    }

    // Purpose:
    // Maps internal application data into invoice so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in VehicleServiceHistoryApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - invoice: The invoice value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Maps internal entities or service results into DTOs defined by the public API contract.
    //
    // Returns:
    // - A ServiceHistoryInvoiceResponse used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private static ServiceHistoryInvoiceResponse ToInvoiceResponse(
        Invoice invoice
    )
    {
        // Step: Return the completed result object to the caller.
        return new ServiceHistoryInvoiceResponse
        {
            InvoiceId = invoice.InvoiceId,
            InvoiceNumber = invoice.InvoiceNumber,
            Status = invoice.Status,
            CurrencyCode = invoice.CurrencyCode,
            Subtotal = invoice.Subtotal,
            TaxAmount = invoice.TaxAmount,
            TotalAmount = invoice.TotalAmount,
            PaymentReference = invoice.PaymentReference,
            IssuedAt = invoice.IssuedAt,
            PaidAt = invoice.PaidAt,

            LineItems = invoice.InvoiceLineItems
                .OrderBy(lineItem => lineItem.Description)
                .Select(lineItem =>
                    new ServiceHistoryInvoiceLineItemResponse
                    {
                        InvoiceLineItemId = lineItem.InvoiceLineItemId,
                        Description = lineItem.Description,
                        Quantity = lineItem.Quantity,
                        UnitPrice = lineItem.UnitPrice,
                        LineTotal = lineItem.LineTotal
                    }
                )
                .ToList()
        };
    }

    // Purpose:
    // Maps internal application data into feedback so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in VehicleServiceHistoryApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - feedback: The feedback value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A ServiceHistoryFeedbackResponse used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private static ServiceHistoryFeedbackResponse ToFeedbackResponse(
        ServiceFeedback feedback
    )
    {
        // Step: Return the completed result object to the caller.
        return new ServiceHistoryFeedbackResponse
        {
            ServiceFeedbackId = feedback.ServiceFeedbackId,
            Rating = feedback.Rating,
            Comments = feedback.Comments,
            CreatedAt = feedback.CreatedAt,
            UpdatedAt = feedback.UpdatedAt
        };
    }
}
