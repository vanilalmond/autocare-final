using AutoCare.Common.Constants;
using AutoCare.Common.Time;
using AutoCare.Data;
using AutoCare.Models;
using AutoCare.Models.Enums;
using AutoCare.ViewModels.ManagerReports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text;

namespace AutoCare.Controllers;

// This MVC controller provides manager reporting pages. It coordinates filtered operational reporting and CSV export.
// Access is intended for Manager users where authorization is declared. The controller keeps HTTP and view concerns here while delegating reusable business rules to services or carefully scoped Entity Framework queries.
// Actions return views, redirects, challenges, or not-found results without exposing internal database details.
[Authorize(Roles = AppRoles.Manager)]
public class ManagerReportsController : Controller
{
    private const int PageSize = 20;

    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    // Purpose:
    // Creates the controller and stores the dependencies required to serve its filtered operational reporting and CSV export actions.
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
    public ManagerReportsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager
    )
    {
        _context = context;
        _userManager = userManager;
    }

    // Purpose:
    // Displays the main filtered operational reporting and CSV export page, applying any available filters and pagination before rendering the view.
    //
    // Called by:
    // The GET MVC action for `/ManagerReports/Index` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Manager workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - filters (ManagerOperationalReportFilterViewModel): The value supplied by MVC model binding or by the calling helper.
    // - pageNumber (int): The one-based page number requested for paginated results.
    //
    // Process:
    // 1. Validates the submitted view model and redisplays the form when validation fails.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    [HttpGet]
    public async Task<IActionResult> Index(
        ManagerOperationalReportFilterViewModel filters,
        int pageNumber = 1
    )
    {
        pageNumber = Math.Max(pageNumber, 1);

        await PopulateFilterOptionsAsync(filters);

        if (!IsDateRangeValid(filters))
        {
            ModelState.AddModelError(
                string.Empty,
                "The end date must be the same as or later than the start date."
            );
        }

        var bookingQuery = BuildBookingQuery(
            filters,
            // Redisplay the form when MVC validation has detected missing or invalid submitted values.
            applyDateRange: ModelState.IsValid
        );

        var report = await BuildReportAsync(
            bookingQuery,
            filters,
            pageNumber
        );

        // Render the MVC view with the prepared model and any validation messages.
        return View(report);
    }

    // Purpose:
    // Builds the manager's filtered operational report and returns the detailed rows as a downloadable CSV file.
    //
    // Called by:
    // The GET MVC action for `/ManagerReports/ExportCsv` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Manager workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - filters (ManagerOperationalReportFilterViewModel): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A downloadable file result containing the generated report.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpGet]
    public async Task<IActionResult> ExportCsv(
        ManagerOperationalReportFilterViewModel filters
    )
    {
        if (!IsDateRangeValid(filters))
        {
            return BadRequest(
                "The end date must be the same as or later than the start date."
            );
        }

        var bookingQuery = BuildBookingQuery(
            filters,
            applyDateRange: true
        );

        var rows = await bookingQuery
            .OrderByDescending(booking => booking.CreatedAt)
            .Select(booking => new ManagerReportCsvRow
            {
                BookingReference = booking.BookingReference,
                CreatedAt = booking.CreatedAt,
                RequestedAppointmentAt =
                    booking.RequestedAppointmentAt,
                ScheduledAppointmentAt =
                    booking.ScheduledAppointmentAt,
                Status = booking.Status,
                ServiceCentreName = booking.ServiceCentre == null
                    ? "Unassigned"
                    : booking.ServiceCentre.Name,
                MechanicFullName = booking.Assignment == null
                    ? "Unassigned"
                    : booking.Assignment.MechanicUser.FullName,
                CustomerFullName = booking.CustomerUser.FullName,
                VehicleRegistrationNumber =
                    booking.Vehicle.RegistrationNumber,
                EstimatedServiceTotal = booking.BookingServiceItems
                    .Sum(item => (decimal?)item.BasePriceAtBooking) ?? 0m,
                InvoiceNumber = booking.Invoice == null
                    ? null
                    : booking.Invoice.InvoiceNumber,
                InvoiceStatus = booking.Invoice == null
                    ? null
                    : booking.Invoice.Status,
                InvoiceTotal = booking.Invoice == null
                    ? null
                    : booking.Invoice.TotalAmount,
                LatestPaymentStatus = booking.Invoice == null
                    ? null
                    : booking.Invoice.PaymentTransactions
                        .OrderByDescending(payment => payment.CreatedAt)
                        .Select(payment =>
                            (PaymentTransactionStatus?)payment.Status
                        )
                        .FirstOrDefault()
            })
            .ToListAsync(HttpContext.RequestAborted);

        var csv = BuildCsv(rows);

        var fileName =
            $"autocare-manager-report-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv";

        return File(
            Encoding.UTF8.GetBytes(csv),
            "text/csv; charset=utf-8",
            fileName
        );
    }

    // Purpose:
    // Builds a report  object from existing domain data so the caller can render or return a consistent result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - bookingQuery (IQueryable<ServiceBooking>): The value supplied by MVC model binding or by the calling helper.
    // - filters (ManagerOperationalReportFilterViewModel): The value supplied by MVC model binding or by the calling helper.
    // - pageNumber (int): The one-based page number requested for paginated results.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task<ManagerOperationalReportsViewModel> BuildReportAsync(
        IQueryable<ServiceBooking> bookingQuery,
        ManagerOperationalReportFilterViewModel filters,
        int pageNumber
    )
    {
        var filteredBookingCount = await bookingQuery.CountAsync(
            HttpContext.RequestAborted
        );

        var totalPages = filteredBookingCount == 0
            ? 1
            : (int)Math.Ceiling(
                (double)filteredBookingCount / PageSize
            );

        pageNumber = Math.Min(pageNumber, totalPages);

        var bookingStatusRows = await bookingQuery
            .GroupBy(booking => booking.Status)
            .Select(group => new
            {
                Status = group.Key,
                Count = group.Count()
            })
            .ToListAsync(HttpContext.RequestAborted);

        var bookingStatusSummary = Enum.GetValues<BookingStatus>()
            .Select(status => new ManagerReportBookingStatusSummaryViewModel
            {
                Status = status,
                Count = bookingStatusRows
                    .FirstOrDefault(item => item.Status == status)
                    ?.Count ?? 0
            })
            .ToList();

        var serviceCentreSummary = await bookingQuery
            .GroupBy(booking => new
            {
                booking.ServiceCentreId,
                ServiceCentreName = booking.ServiceCentre == null
                    ? "Unassigned"
                    : booking.ServiceCentre.Name
            })
            .Select(group =>
                new ManagerReportServiceCentreSummaryViewModel
                {
                    ServiceCentreId = group.Key.ServiceCentreId,
                    ServiceCentreName = group.Key.ServiceCentreName,
                    TotalBookings = group.Count(),
                    ActiveBookings = group.Count(booking =>
                        booking.Status == BookingStatus.Confirmed ||
                        booking.Status == BookingStatus.Assigned ||
                        booking.Status == BookingStatus.InProgress
                    ),
                    CompletedBookings = group.Count(booking =>
                        booking.Status == BookingStatus.Completed
                    )
                }
            )
            .OrderByDescending(summary => summary.CompletedBookings)
            .ThenBy(summary => summary.ServiceCentreName)
            .ToListAsync(HttpContext.RequestAborted);

        var mechanicSummary = await bookingQuery
            .Where(booking => booking.Assignment != null)
            .GroupBy(booking => new
            {
                booking.Assignment!.MechanicUserId,
                booking.Assignment.MechanicUser.FullName
            })
            .Select(group =>
                new ManagerReportMechanicSummaryViewModel
                {
                    MechanicUserId = group.Key.MechanicUserId,
                    MechanicFullName = group.Key.FullName,
                    TotalAssignedBookings = group.Count(),
                    ActiveBookings = group.Count(booking =>
                        booking.Status == BookingStatus.Assigned ||
                        booking.Status == BookingStatus.InProgress
                    ),
                    CompletedBookings = group.Count(booking =>
                        booking.Status == BookingStatus.Completed
                    )
                }
            )
            .OrderByDescending(summary => summary.ActiveBookings)
            .ThenByDescending(summary => summary.CompletedBookings)
            .ThenBy(summary => summary.MechanicFullName)
            .ToListAsync(HttpContext.RequestAborted);

        var filteredBookingIds = bookingQuery
            .Select(booking => booking.BookingId);

        // Build a scoped Entity Framework query and load only the related data required by this workflow.
        var invoiceQuery = _context.Invoices
            .AsNoTracking()
            .Where(invoice => filteredBookingIds.Contains(
                invoice.BookingId
            ));

        var invoiceCount = await invoiceQuery.CountAsync(
            HttpContext.RequestAborted
        );

        var issuedInvoiceValue = await invoiceQuery
            .Where(invoice =>
                invoice.Status == InvoiceStatus.Issued ||
                invoice.Status == InvoiceStatus.Paid
            )
            .SumAsync(
                invoice => (decimal?)invoice.TotalAmount,
                HttpContext.RequestAborted
            ) ?? 0m;

        var paidRevenue = await invoiceQuery
            .Where(invoice => invoice.Status == InvoiceStatus.Paid)
            .SumAsync(
                invoice => (decimal?)invoice.TotalAmount,
                HttpContext.RequestAborted
            ) ?? 0m;

        var outstandingInvoiceValue = await invoiceQuery
            .Where(invoice => invoice.Status == InvoiceStatus.Issued)
            .SumAsync(
                invoice => (decimal?)invoice.TotalAmount,
                HttpContext.RequestAborted
            ) ?? 0m;

        var invoiceIds = invoiceQuery
            .Select(invoice => invoice.InvoiceId);

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var paymentRows = await _context.PaymentTransactions
            .AsNoTracking()
            .Where(payment => invoiceIds.Contains(payment.InvoiceId))
            .GroupBy(payment => payment.Status)
            .Select(group => new
            {
                Status = group.Key,
                Count = group.Count(),
                TotalAmount = group.Sum(payment => payment.Amount)
            })
            .ToListAsync(HttpContext.RequestAborted);

        var paymentStatusSummary =
            Enum.GetValues<PaymentTransactionStatus>()
                .Select(status =>
                    new ManagerReportPaymentStatusSummaryViewModel
                    {
                        Status = status,
                        Count = paymentRows
                            .FirstOrDefault(item =>
                                item.Status == status
                            )
                            ?.Count ?? 0,
                        TotalAmount = paymentRows
                            .FirstOrDefault(item =>
                                item.Status == status
                            )
                            ?.TotalAmount ?? 0m
                    }
                )
                .Where(summary => summary.Count > 0)
                .OrderBy(summary => summary.Status)
                .ToList();

        var feedbackQuery = _context.ServiceFeedbacks
            .AsNoTracking()
            .Where(feedback => filteredBookingIds.Contains(
                feedback.BookingId
            ));

        var feedbackCount = await feedbackQuery.CountAsync(
            HttpContext.RequestAborted
        );

        var averageRating = await feedbackQuery
            .AverageAsync(
                feedback => (decimal?)feedback.Rating,
                HttpContext.RequestAborted
            ) ?? 0m;

        var ratingRows = await feedbackQuery
            .GroupBy(feedback => feedback.Rating)
            .Select(group => new
            {
                Rating = group.Key,
                Count = group.Count()
            })
            .ToListAsync(HttpContext.RequestAborted);

        var ratingSummary = Enumerable.Range(1, 5)
            .Select(rating =>
                new ManagerReportRatingSummaryViewModel
                {
                    Rating = rating,
                    Count = ratingRows
                        .FirstOrDefault(item => item.Rating == rating)
                        ?.Count ?? 0
                }
            )
            .OrderByDescending(summary => summary.Rating)
            .ToList();

        var bookings = await bookingQuery
            .OrderByDescending(booking => booking.CreatedAt)
            .ThenByDescending(booking => booking.BookingReference)
            .Skip((pageNumber - 1) * PageSize)
            .Take(PageSize)
            .Select(booking =>
                new ManagerReportBookingItemViewModel
                {
                    BookingId = booking.BookingId,
                    BookingReference = booking.BookingReference,
                    CreatedAt = booking.CreatedAt,
                    RequestedAppointmentAt =
                        booking.RequestedAppointmentAt,
                    ScheduledAppointmentAt =
                        booking.ScheduledAppointmentAt,
                    Status = booking.Status,
                    CustomerFullName = booking.CustomerUser.FullName,
                    VehicleRegistrationNumber =
                        booking.Vehicle.RegistrationNumber,
                    ServiceCentreName = booking.ServiceCentre == null
                        ? "Unassigned"
                        : booking.ServiceCentre.Name,
                    MechanicFullName = booking.Assignment == null
                        ? "Unassigned"
                        : booking.Assignment.MechanicUser.FullName,
                    EstimatedServiceTotal =
                        booking.BookingServiceItems.Sum(item =>
                            (decimal?)item.BasePriceAtBooking
                        ) ?? 0m,
                    InvoiceNumber = booking.Invoice == null
                        ? null
                        : booking.Invoice.InvoiceNumber,
                    InvoiceStatus = booking.Invoice == null
                        ? null
                        : booking.Invoice.Status,
                    InvoiceTotal = booking.Invoice == null
                        ? null
                        : booking.Invoice.TotalAmount
                }
            )
            .ToListAsync(HttpContext.RequestAborted);

        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new ManagerOperationalReportsViewModel
        {
            Filters = filters,
            GeneratedAt = DateTimeOffset.UtcNow,
            FilteredBookingCount = filteredBookingCount,
            InvoiceCount = invoiceCount,
            IssuedInvoiceValue = issuedInvoiceValue,
            PaidRevenue = paidRevenue,
            OutstandingInvoiceValue = outstandingInvoiceValue,
            FeedbackCount = feedbackCount,
            AverageRating = Math.Round(
                averageRating,
                2,
                MidpointRounding.AwayFromZero
            ),
            BookingStatusSummary = bookingStatusSummary,
            ServiceCentreSummary = serviceCentreSummary,
            MechanicSummary = mechanicSummary,
            PaymentStatusSummary = paymentStatusSummary,
            RatingSummary = ratingSummary,
            Bookings = bookings,
            PageNumber = pageNumber,
            PageSize = PageSize,
            TotalCount = filteredBookingCount
        };
    }

    // Purpose:
    // Builds a booking query object from existing domain data so the caller can render or return a consistent result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - filters (ManagerOperationalReportFilterViewModel): The value supplied by MVC model binding or by the calling helper.
    // - applyDateRange (bool): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private IQueryable<ServiceBooking> BuildBookingQuery(
        ManagerOperationalReportFilterViewModel filters,
        bool applyDateRange
    )
    {
        // Build a scoped Entity Framework query and load only the related data required by this workflow.
        var query = _context.ServiceBookings
            .AsNoTracking()
            .AsQueryable();

        if (applyDateRange && filters.StartDate.HasValue)
        {
            var start = CreateUtcDateBoundary(
                filters.StartDate.Value
            );

            query = query.Where(booking =>
                booking.CreatedAt >= start
            );
        }

        if (applyDateRange && filters.EndDate.HasValue)
        {
            var endExclusive = CreateUtcDateBoundary(
                filters.EndDate.Value.AddDays(1)
            );

            query = query.Where(booking =>
                booking.CreatedAt < endExclusive
            );
        }

        if (filters.Status.HasValue)
        {
            query = query.Where(booking =>
                booking.Status == filters.Status.Value
            );
        }

        if (filters.ServiceCentreId.HasValue)
        {
            query = query.Where(booking =>
                booking.ServiceCentreId ==
                    filters.ServiceCentreId.Value
            );
        }

        if (!string.IsNullOrWhiteSpace(filters.MechanicUserId))
        {
            query = query.Where(booking =>
                booking.Assignment != null &&
                booking.Assignment.MechanicUserId ==
                    filters.MechanicUserId
            );
        }

        return query;
    }

    // Purpose:
    // Populates the filter options  with related data and display values required by the form or page.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - filters (ManagerOperationalReportFilterViewModel): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task PopulateFilterOptionsAsync(
        ManagerOperationalReportFilterViewModel filters
    )
    {
        filters.StatusOptions = Enum.GetValues<BookingStatus>()
            .Select(status =>
                new ManagerReportStatusOptionViewModel
                {
                    Status = status,
                    DisplayName = status.ToString()
                }
            )
            .ToList();

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        filters.ServiceCentreOptions = await _context.ServiceCentres
            .AsNoTracking()
            .OrderBy(serviceCentre => serviceCentre.Name)
            .Select(serviceCentre =>
                new ManagerReportServiceCentreOptionViewModel
                {
                    ServiceCentreId =
                        serviceCentre.ServiceCentreId,
                    Name = serviceCentre.Name,
                    City = serviceCentre.City,
                    IsActive = serviceCentre.IsActive
                }
            )
            .ToListAsync(HttpContext.RequestAborted);

        var mechanics = await _userManager.GetUsersInRoleAsync(
            AppRoles.Mechanic
        );

        filters.MechanicOptions = mechanics
            .OrderBy(mechanic => mechanic.FullName)
            .Select(mechanic =>
                new ManagerReportMechanicOptionViewModel
                {
                    MechanicUserId = mechanic.Id,
                    FullName = mechanic.FullName,
                    Email = mechanic.Email ?? string.Empty,
                    IsActive = mechanic.IsActive
                }
            )
            .ToList();
    }

    // Purpose:
    // Checks whether the current data satisfies the rules represented by is date range valid.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - filters (ManagerOperationalReportFilterViewModel): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static bool IsDateRangeValid(
        ManagerOperationalReportFilterViewModel filters
    )
    {
        return !filters.StartDate.HasValue ||
               !filters.EndDate.HasValue ||
               filters.StartDate.Value <= filters.EndDate.Value;
    }

    // Purpose:
    // Supports the filtered operational reporting and CSV export workflow by performing the create utc date boundary operation and returning a controller-appropriate result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - date (DateOnly): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static DateTimeOffset CreateUtcDateBoundary(DateOnly date)
    {
        // A date selected in the manager UI represents an AutoCare/Malaysia
        // calendar day. Build local midnight first, then convert the instant
        // to UTC before EF/Npgsql uses it in a PostgreSQL timestamptz query.
        return AutoCareTime
            .FromAutoCareLocalDateTime(
                date.ToDateTime(TimeOnly.MinValue)
            )
            .ToUniversalTime();
    }

    // Purpose:
    // Converts report rows into a correctly escaped CSV document suitable for download or spreadsheet import.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - rows (IReadOnlyList<ManagerReportCsvRow>): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static string BuildCsv(
        IReadOnlyList<ManagerReportCsvRow> rows
    )
    {
        var builder = new StringBuilder();

        builder.AppendLine(
            "Booking Reference,Created UTC,Requested Appointment UTC,Scheduled Appointment UTC,Status,Service Centre,Mechanic,Customer,Vehicle,Estimated Service Total (MYR),Invoice Number,Invoice Status,Invoice Total (MYR),Latest Payment Status"
        );

        foreach (var row in rows)
        {
            var values = new[]
            {
                row.BookingReference,
                FormatDate(row.CreatedAt),
                FormatDate(row.RequestedAppointmentAt),
                FormatDate(row.ScheduledAppointmentAt),
                row.Status.ToString(),
                row.ServiceCentreName,
                row.MechanicFullName,
                row.CustomerFullName,
                row.VehicleRegistrationNumber,
                row.EstimatedServiceTotal.ToString(
                    "0.00",
                    CultureInfo.InvariantCulture
                ),
                row.InvoiceNumber ?? string.Empty,
                row.InvoiceStatus?.ToString() ?? string.Empty,
                row.InvoiceTotal?.ToString(
                    "0.00",
                    CultureInfo.InvariantCulture
                ) ?? string.Empty,
                row.LatestPaymentStatus?.ToString() ?? string.Empty
            };

            builder.AppendLine(
                string.Join(",", values.Select(EscapeCsvValue))
            );
        }

        return builder.ToString();
    }

    // Purpose:
    // Formats the supplied value for date without changing the underlying domain data.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - value (DateTimeOffset?): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static string FormatDate(DateTimeOffset? value)
    {
        return value?.ToAutoCareTime().ToString(
            "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture
        ) ?? string.Empty;
    }

    // Purpose:
    // Formats the supplied value for date without changing the underlying domain data.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - value (DateTimeOffset): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static string FormatDate(DateTimeOffset value)
    {
        return value.ToAutoCareTime().ToString(
            "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture
        );
    }

    // Purpose:
    // Escapes a value so commas, quotation marks, and line breaks cannot corrupt the generated CSV structure.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - value (string): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static string EscapeCsvValue(string value)
    {
        var escaped = value.Replace("\"", "\"\"");

        return $"\"{escaped}\"";
    }

    private sealed class ManagerReportCsvRow
    {
        public string BookingReference { get; init; } = string.Empty;

        public DateTimeOffset CreatedAt { get; init; }

        public DateTimeOffset RequestedAppointmentAt { get; init; }

        public DateTimeOffset? ScheduledAppointmentAt { get; init; }

        public BookingStatus Status { get; init; }

        public string ServiceCentreName { get; init; } = string.Empty;

        public string MechanicFullName { get; init; } = string.Empty;

        public string CustomerFullName { get; init; } = string.Empty;

        public string VehicleRegistrationNumber { get; init; } = string.Empty;

        public decimal EstimatedServiceTotal { get; init; }

        public string? InvoiceNumber { get; init; }

        public InvoiceStatus? InvoiceStatus { get; init; }

        public decimal? InvoiceTotal { get; init; }

        public PaymentTransactionStatus? LatestPaymentStatus { get; init; }
    }
}
