using AutoCare.Common.Constants;
using AutoCare.Common.Time;
using AutoCare.Data;
using AutoCare.Models;
using AutoCare.Models.Enums;
using AutoCare.ViewModels.ManagerOperations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Controllers;

// This MVC controller provides manager operational overview pages. It coordinates operational metrics, workload visibility, and customer feedback.
// Access is intended for Manager users where authorization is declared. The controller keeps HTTP and view concerns here while delegating reusable business rules to services or carefully scoped Entity Framework queries.
// Actions return views, redirects, challenges, or not-found results without exposing internal database details.
[Authorize(Roles = AppRoles.Manager)]
public class ManagerOperationsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    // Purpose:
    // Creates the controller and stores the dependencies required to serve its operational metrics, workload visibility, and customer feedback actions.
    //
    // Used by:
    // ASP.NET Core dependency injection when the MVC controller is instantiated.
    //
    // Inputs:
    // - context (ApplicationDbContext): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    // - userManager (UserManager<ApplicationUser>): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    public ManagerOperationsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager
    )
    {
        _context = context;
        _userManager = userManager;
    }

    // Purpose:
    // Displays the main operational metrics, workload visibility, and customer feedback page, applying any available filters and pagination before rendering the view.
    //
    // Called by:
    // The GET MVC action for `/ManagerOperations/Index` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Manager workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var now = DateTimeOffset.UtcNow;

        // PostgreSQL timestamptz values must be queried with UTC DateTimeOffset
        // parameters. AutoCareTime returns the local Malaysia day boundary (+08:00),
        // so convert the boundary instants to UTC before EF/Npgsql sends them.
        var startOfToday = AutoCareTime
            .StartOfCurrentAutoCareDay()
            .ToUniversalTime();
        var startOfTomorrow = startOfToday.AddDays(1);

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var totalBookings = await _context.ServiceBookings
            .AsNoTracking()
            .CountAsync(HttpContext.RequestAborted);

        var todayScheduledBookings = await _context.ServiceBookings
            .AsNoTracking()
            .CountAsync(
                booking =>
                    booking.ScheduledAppointmentAt.HasValue &&
                    booking.ScheduledAppointmentAt >= startOfToday &&
                    booking.ScheduledAppointmentAt < startOfTomorrow &&
                    booking.Status != BookingStatus.Cancelled &&
                    booking.Status != BookingStatus.Rejected,
                HttpContext.RequestAborted
            );

        var bookingStatusCounts = await _context.ServiceBookings
            .AsNoTracking()
            .GroupBy(booking => booking.Status)
            .Select(group => new
            {
                Status = group.Key,
                Count = group.Count()
            })
            .ToListAsync(HttpContext.RequestAborted);

        var bookingStatusSummary = Enum.GetValues<BookingStatus>()
            .Select(status => new ManagerBookingStatusViewModel
            {
                Status = status,
                Count = bookingStatusCounts
                    .FirstOrDefault(item => item.Status == status)
                    ?.Count ?? 0
            })
            .ToList();

        var pendingBookings = bookingStatusSummary
            .First(item => item.Status == BookingStatus.Pending)
            .Count;

        var activeBookings = bookingStatusSummary
            .Where(item =>
                item.Status == BookingStatus.Confirmed ||
                item.Status == BookingStatus.Assigned ||
                item.Status == BookingStatus.InProgress
            )
            .Sum(item => item.Count);

        var completedBookings = bookingStatusSummary
            .First(item => item.Status == BookingStatus.Completed)
            .Count;

        var completedEstimatedRevenue = await _context.BookingServiceItems
            .AsNoTracking()
            .Where(item =>
                item.ServiceBooking.Status == BookingStatus.Completed
            )
            .SumAsync(
                item => (decimal?)item.BasePriceAtBooking,
                HttpContext.RequestAborted
            ) ?? 0m;

        var workloadRows = await _context.BookingAssignments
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
            .ToListAsync(HttpContext.RequestAborted);

        var workloadByMechanicId = workloadRows.ToDictionary(
            item => item.MechanicUserId
        );

        var mechanicUsers = await _userManager.GetUsersInRoleAsync(
            AppRoles.Mechanic
        );

        var mechanicWorkloads = mechanicUsers
            .Where(mechanic => mechanic.IsActive)
            .Select(mechanic =>
            {
                workloadByMechanicId.TryGetValue(
                    mechanic.Id,
                    out var workload
                );

                // Build the request or view model that forms the boundary between domain data and the user interface.
                return new ManagerMechanicWorkloadViewModel
                {
                    MechanicUserId = mechanic.Id,
                    MechanicFullName = mechanic.FullName,
                    MechanicEmail = mechanic.Email ?? string.Empty,
                    AssignedBookings = workload?.AssignedBookings ?? 0,
                    InProgressBookings = workload?.InProgressBookings ?? 0
                };
            })
            .OrderByDescending(mechanic => mechanic.ActiveWorkload)
            .ThenBy(mechanic => mechanic.MechanicFullName)
            .ToList();

        var serviceCentrePerformance = await _context.ServiceCentres
            .AsNoTracking()
            .Select(serviceCentre =>
                new ManagerServiceCentrePerformanceViewModel
                {
                    ServiceCentreId = serviceCentre.ServiceCentreId,
                    ServiceCentreName = serviceCentre.Name,
                    City = serviceCentre.City,
                    IsActive = serviceCentre.IsActive,
                    TotalBookings = serviceCentre.ServiceBookings.Count,
                    ActiveBookings = serviceCentre.ServiceBookings.Count(
                        booking =>
                            booking.Status == BookingStatus.Confirmed ||
                            booking.Status == BookingStatus.Assigned ||
                            booking.Status == BookingStatus.InProgress
                    ),
                    CompletedBookings = serviceCentre.ServiceBookings.Count(
                        booking => booking.Status == BookingStatus.Completed
                    )
                }
            )
            .OrderByDescending(serviceCentre =>
                serviceCentre.CompletedBookings
            )
            .ThenBy(serviceCentre => serviceCentre.ServiceCentreName)
            .ToListAsync(HttpContext.RequestAborted);

        var recentBookings = await _context.ServiceBookings
            .AsNoTracking()
            .OrderByDescending(booking => booking.CreatedAt)
            .Take(10)
            .Select(booking => new ManagerRecentBookingViewModel
            {
                BookingId = booking.BookingId,
                BookingReference = booking.BookingReference,
                CustomerFullName = booking.CustomerUser.FullName,
                VehicleRegistrationNumber =
                    booking.Vehicle.RegistrationNumber,
                ServiceCentreName = booking.ServiceCentre == null
                    ? "Not assigned"
                    : booking.ServiceCentre.Name,
                Status = booking.Status,
                ScheduledAppointmentAt =
                    booking.ScheduledAppointmentAt,
                CreatedAt = booking.CreatedAt
            })
            .ToListAsync(HttpContext.RequestAborted);

        // Render the MVC view with the prepared model and any validation messages.
        return View(new ManagerDashboardViewModel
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
            ServiceCentrePerformance = serviceCentrePerformance,
            RecentBookings = recentBookings
        });
    }

    // Purpose:
    // Supports the operational metrics, workload visibility, and customer feedback workflow by performing the feedback operation and returning a controller-appropriate result.
    //
    // Called by:
    // The GET MVC action for `/ManagerOperations/Feedback` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Manager workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - rating (int?): An optional filter or state value used to narrow or control the operation.
    // - pageNumber (int): The one-based page number requested for paginated results.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpGet]
    public async Task<IActionResult> Feedback(
        int? rating,
        int pageNumber = 1
    )
    {
        if (rating is < 1 or > 5)
        {
            rating = null;
        }

        pageNumber = Math.Max(pageNumber, 1);
        const int pageSize = 10;

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var totalFeedbackCount = await _context.ServiceFeedbacks
            .AsNoTracking()
            .CountAsync(HttpContext.RequestAborted);

        var averageRating = await _context.ServiceFeedbacks
            .AsNoTracking()
            .AverageAsync(
                feedback => (decimal?)feedback.Rating,
                HttpContext.RequestAborted
            ) ?? 0m;

        var ratingRows = await _context.ServiceFeedbacks
            .AsNoTracking()
            .GroupBy(feedback => feedback.Rating)
            .Select(group => new
            {
                Rating = group.Key,
                Count = group.Count()
            })
            .ToListAsync(HttpContext.RequestAborted);

        var ratingDistribution = Enumerable.Range(1, 5)
            .Select(currentRating => new ManagerRatingDistributionViewModel
            {
                Rating = currentRating,
                Count = ratingRows
                    .FirstOrDefault(item =>
                        item.Rating == currentRating
                    )
                    ?.Count ?? 0
            })
            .OrderByDescending(item => item.Rating)
            .ToList();

        // Build a scoped Entity Framework query and load only the related data required by this workflow.
        var feedbackQuery = _context.ServiceFeedbacks
            .AsNoTracking()
            .Include(feedback => feedback.Booking)
                .ThenInclude(booking => booking.Vehicle)
            .Include(feedback => feedback.CustomerUser)
            .AsQueryable();

        if (rating.HasValue)
        {
            feedbackQuery = feedbackQuery.Where(feedback =>
                feedback.Rating == rating.Value
            );
        }

        var filteredCount = await feedbackQuery.CountAsync(
            HttpContext.RequestAborted
        );

        var totalPages = filteredCount == 0
            ? 1
            : (int)Math.Ceiling((double)filteredCount / pageSize);

        pageNumber = Math.Min(pageNumber, totalPages);

        var feedbackItems = await feedbackQuery
            .OrderByDescending(feedback => feedback.UpdatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(feedback => new ManagerFeedbackItemViewModel
            {
                ServiceFeedbackId = feedback.ServiceFeedbackId,
                BookingId = feedback.BookingId,
                BookingReference = feedback.Booking.BookingReference,
                CustomerFullName = feedback.CustomerUser.FullName,
                VehicleRegistrationNumber =
                    feedback.Booking.Vehicle.RegistrationNumber,
                Rating = feedback.Rating,
                Comments = feedback.Comments,
                UpdatedAt = feedback.UpdatedAt
            })
            .ToListAsync(HttpContext.RequestAborted);

        // Render the MVC view with the prepared model and any validation messages.
        return View(new ManagerFeedbackListViewModel
        {
            TotalFeedbackCount = totalFeedbackCount,
            AverageRating = Math.Round(
                averageRating,
                2,
                MidpointRounding.AwayFromZero
            ),
            RatingDistribution = ratingDistribution,
            FeedbackItems = feedbackItems,
            SelectedRating = rating,
            PageNumber = pageNumber,
            PageSize = pageSize,
            FilteredCount = filteredCount
        });
    }
}
