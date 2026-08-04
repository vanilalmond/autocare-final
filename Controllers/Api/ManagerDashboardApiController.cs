using AutoCare.Common.Constants;
using AutoCare.Common.Time;
using AutoCare.Common.Responses;
using AutoCare.Data;
using AutoCare.DTOs.ManagerDashboard;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles manager dashboard HTTP requests under /api/manager/dashboard. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Access is restricted by the controller authorization policy (AppRoles.Manager).
[ApiController]
[Route("api/manager/dashboard")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Manager
)]
public class ManagerDashboardApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    // Purpose:
    // Initializes ManagerDashboardApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates ManagerDashboardApiController.
    //
    // Inputs:
    // - context: The Entity Framework database context used for AutoCare persistence and queries.
    // - userManager: An injected dependency retained for use by the controller request handlers.
    //
    // Process:
    // 1. Stores the dependencies supplied by ASP.NET Core dependency injection so later request handlers can reuse them.
    //
    // Returns:
    // - A fully initialized controller instance ready to process requests.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    public ManagerDashboardApiController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager
    )
    {
        // Step: Retain the context dependency so later controller operations can use it through dependency injection.
        _context = context;
        // Step: Retain the user manager dependency so later controller operations can use it through dependency injection.
        _userManager = userManager;
    }

    // Purpose:
    // Retrieves dashboard required by the current workflow and returns a controlled result when the requested data is unavailable.
    //
    // Called by:
    // The GET /api/manager/dashboard endpoint. The controller requires an authenticated JWT with role AppRoles.Manager.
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
    [HttpGet]
    public async Task<
        ActionResult<ApiResponse<ManagerDashboardResponse>>
    > GetDashboard()
    {
        var now = DateTimeOffset.UtcNow;

        // PostgreSQL timestamptz values must be queried with UTC DateTimeOffset
        // parameters. AutoCareTime returns the local Malaysia day boundary (+08:00),
        // so convert the boundary instants to UTC before EF/Npgsql sends them.
        var startOfToday = AutoCareTime
            .StartOfCurrentAutoCareDay()
            .ToUniversalTime();
        var startOfTomorrow = startOfToday.AddDays(1);

        // Step: Count the matching records for pagination or summary information.
        var totalBookings = await _context.ServiceBookings
            .AsNoTracking()
            .CountAsync();

        // Step: Count the matching records for pagination or summary information.
        var todayScheduledBookings = await _context.ServiceBookings
            .AsNoTracking()
            .CountAsync(booking =>
                booking.ScheduledAppointmentAt != null &&
                booking.ScheduledAppointmentAt >= startOfToday &&
                booking.ScheduledAppointmentAt < startOfTomorrow &&
                booking.Status != BookingStatus.Cancelled &&
                booking.Status != BookingStatus.Rejected
            );

        // Step: Load the records and related data required by this operation.
        var bookingStatusSummary = await _context.ServiceBookings
            .AsNoTracking()
            .GroupBy(booking => booking.Status)
            .Select(group => new BookingStatusCountResponse
            {
                // Step: Execute the query and materialize the matching records.
                Status = group.Key,
                Count = group.Count()
            })
            .OrderBy(summary => summary.Status)
            .ToListAsync();

        var pendingBookings = bookingStatusSummary
            .FirstOrDefault(summary =>
                summary.Status == BookingStatus.Pending
            )?.Count ?? 0;

        var activeBookings = bookingStatusSummary
            .Where(summary =>
                summary.Status == BookingStatus.Confirmed ||
                summary.Status == BookingStatus.Assigned ||
                summary.Status == BookingStatus.InProgress
            )
            .Sum(summary => summary.Count);

        var completedBookings = bookingStatusSummary
            .FirstOrDefault(summary =>
                summary.Status == BookingStatus.Completed
            )?.Count ?? 0;

        // Step: Load the records and related data required by this operation.
        var completedEstimatedRevenue = await _context.BookingServiceItems
            .AsNoTracking()
            .Where(item =>
                item.ServiceBooking.Status == BookingStatus.Completed
            )
            .SumAsync(item => (decimal?)item.BasePriceAtBooking) ?? 0m;

        // Step: Delegate the get users in role operation to user manager, which owns the related business rules.
        var mechanics = await _userManager.GetUsersInRoleAsync(
            AppRoles.Mechanic
        );

        var activeMechanics = mechanics
            .Where(mechanic => mechanic.IsActive)
            .OrderBy(mechanic => mechanic.FullName)
            .ToList();

        // Step: Load the records and related data required by this operation.
        var workloadData = await _context.BookingAssignments
            .AsNoTracking()
            .Where(assignment =>
                assignment.Booking.Status == BookingStatus.Assigned ||
                assignment.Booking.Status == BookingStatus.InProgress
            )
            .GroupBy(assignment => assignment.MechanicUserId)
            .Select(group => new
            {
                MechanicUserId = group.Key,

                AssignedBookings = group.Count(assignment =>
                    assignment.Booking.Status == BookingStatus.Assigned
                ),

                InProgressBookings = group.Count(assignment =>
                    assignment.Booking.Status == BookingStatus.InProgress
                )
            })
            .ToListAsync();

        var mechanicWorkloads = activeMechanics
            .Select(mechanic =>
            {
                var workload = workloadData.FirstOrDefault(item =>
                    item.MechanicUserId == mechanic.Id
                );

                return new MechanicWorkloadResponse
                {
                    MechanicUserId = mechanic.Id,
                    MechanicFullName = mechanic.FullName,
                    MechanicEmail = mechanic.Email ?? string.Empty,
                    AssignedBookings = workload?.AssignedBookings ?? 0,
                    InProgressBookings = workload?.InProgressBookings ?? 0
                };
            })
            .OrderByDescending(workload => workload.ActiveWorkload)
            .ThenBy(workload => workload.MechanicFullName)
            .ToList();

        // Step: Load the records and related data required by this operation.
        var recentBookings = await _context.ServiceBookings
            .AsNoTracking()
            .Include(booking => booking.CustomerUser)
            .Include(booking => booking.Vehicle)
            .OrderByDescending(booking => booking.CreatedAt)
            .Take(10)
            .Select(booking => new RecentBookingResponse
            {
                BookingId = booking.BookingId,
                BookingReference = booking.BookingReference,
                CustomerFullName = booking.CustomerUser.FullName,
                VehicleRegistrationNumber =
                    booking.Vehicle.RegistrationNumber,
                Status = booking.Status,
                ScheduledAppointmentAt =
                    booking.ScheduledAppointmentAt,
                CreatedAt = booking.CreatedAt
            })
            .ToListAsync();

        // Step: Create the new object using the validated data required by this operation.
        var response = new ManagerDashboardResponse
        {
            GeneratedAt = now,
            TotalBookings = totalBookings,
            TodayScheduledBookings = todayScheduledBookings,
            PendingBookings = pendingBookings,
            ActiveBookings = activeBookings,
            CompletedBookings = completedBookings,
            CompletedEstimatedRevenue = completedEstimatedRevenue,
            BookingStatusSummary = bookingStatusSummary,
            MechanicWorkloads = mechanicWorkloads,
            RecentBookings = recentBookings
        };

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<ManagerDashboardResponse>.SuccessResponse(
                response,
                "Manager dashboard retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }
}
