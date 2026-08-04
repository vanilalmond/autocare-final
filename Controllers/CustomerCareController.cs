using AutoCare.Common.Constants;
using AutoCare.Common.Time;
using AutoCare.Data;
using AutoCare.Models;
using AutoCare.Models.Enums;
using AutoCare.ViewModels.CustomerCare;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AutoCare.Controllers;

// This MVC controller provides customer aftercare pages. It coordinates service history, reminders, notifications, mileage, and feedback.
// Access is intended for Customer users where authorization is declared. The controller keeps HTTP and view concerns here while delegating reusable business rules to services or carefully scoped Entity Framework queries.
// Actions return views, redirects, challenges, or not-found results without exposing internal database details.
[Authorize(Roles = AppRoles.Customer)]
public class CustomerCareController : Controller
{
    private readonly ApplicationDbContext _context;

    // Purpose:
    // Creates the controller and stores the dependencies required to serve its service history, reminders, notifications, mileage, and feedback actions.
    //
    // Used by:
    // ASP.NET Core dependency injection when the MVC controller is instantiated.
    //
    // Inputs:
    // - context (ApplicationDbContext): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    public CustomerCareController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Purpose:
    // Displays the main service history, reminders, notifications, mileage, and feedback page, applying any available filters and pagination before rendering the view.
    //
    // Called by:
    // The GET MVC action for `/CustomerCare/Index` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Process:
    // 1. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpGet]
    public IActionResult Index()
    {
        // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
        return RedirectToAction(nameof(ServiceHistory));
    }

    // Purpose:
    // Displays the authenticated customer's completed service history, optionally filtered by vehicle and divided into pages.
    //
    // Called by:
    // The GET MVC action for `/CustomerCare/ServiceHistory` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - vehicleId (Guid?): The identifier used to locate and scope the relevant application record.
    // - pageNumber (int): The one-based page number requested for paginated results.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Builds or executes Entity Framework queries with the related data needed by the page.
    // 3. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> ServiceHistory(
        Guid? vehicleId,
        int pageNumber = 1
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        const int pageSize = 10;
        pageNumber = Math.Max(pageNumber, 1);

        var vehicles = await GetVehicleOptionsAsync(customerUserId);

        if (!vehicles.Any())
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View(new CustomerServiceHistoryListViewModel
            {
                Vehicles = vehicles,
                SelectedVehicleId = null,
                PageNumber = 1,
                PageSize = pageSize,
                TotalCount = 0
            });
        }

        var selectedVehicleId = vehicleId.HasValue &&
            vehicles.Any(vehicle => vehicle.VehicleId == vehicleId.Value)
                ? vehicleId.Value
                : vehicles.First().VehicleId;

        // Build a scoped Entity Framework query and load only the related data required by this workflow.
        var query = _context.ServiceBookings
            .AsNoTracking()
            .AsSplitQuery()
            .Include(booking => booking.Vehicle)
            .Include(booking => booking.BookingServiceItems)
            .Include(booking => booking.ProgressUpdates)
            .Include(booking => booking.Invoice)
            .Include(booking => booking.Feedback)
            .Include(booking => booking.AdditionalRepairRecommendations)
                .ThenInclude(recommendation => recommendation.Items)
            .Where(booking =>
                booking.CustomerUserId == customerUserId &&
                booking.VehicleId == selectedVehicleId &&
                booking.Status == BookingStatus.Completed
            );

        var totalCount = await query.CountAsync(HttpContext.RequestAborted);
        var totalPages = totalCount == 0
            ? 1
            : (int)Math.Ceiling((double)totalCount / pageSize);

        pageNumber = Math.Min(pageNumber, totalPages);

        var bookings = await query
            .OrderByDescending(booking => booking.UpdatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(HttpContext.RequestAborted);

        return View(new CustomerServiceHistoryListViewModel
        {
            Vehicles = vehicles,
            SelectedVehicleId = selectedVehicleId,
            HistoryItems = bookings
                .Select(ToHistoryItem)
                .ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    // Purpose:
    // Displays the details of one completed service booking after confirming that it belongs to the authenticated customer and selected vehicle.
    //
    // Called by:
    // The GET MVC action for `/CustomerCare/ServiceHistoryDetails` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - vehicleId (Guid): The identifier used to locate and scope the relevant application record.
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Builds or executes Entity Framework queries with the related data needed by the page.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> ServiceHistoryDetails(
        Guid vehicleId,
        Guid bookingId
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var booking = await _context.ServiceBookings
            .AsNoTracking()
            .AsSplitQuery()
            .Include(existingBooking => existingBooking.Vehicle)
            .Include(existingBooking => existingBooking.BookingServiceItems)
            .Include(existingBooking => existingBooking.ProgressUpdates)
                .ThenInclude(update => update.MechanicUser)
            .Include(existingBooking => existingBooking.Invoice!)
                .ThenInclude(invoice => invoice.InvoiceLineItems)
            .Include(existingBooking => existingBooking.Feedback)
            .Include(existingBooking =>
                existingBooking.AdditionalRepairRecommendations
            )
                .ThenInclude(recommendation => recommendation.Items)
            .FirstOrDefaultAsync(existingBooking =>
                existingBooking.BookingId == bookingId &&
                existingBooking.VehicleId == vehicleId &&
                existingBooking.CustomerUserId == customerUserId &&
                existingBooking.Status == BookingStatus.Completed,
                HttpContext.RequestAborted
            );

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        var originalServiceTotal = booking.BookingServiceItems.Sum(
            item => item.BasePriceAtBooking
        );

        var approvedRepairTotal =
            GetApprovedRepairItems(booking).Sum(
                item => item.EstimatedLineTotal
            );

        // Render the MVC view with the prepared model and any validation messages.
        return View(new CustomerServiceHistoryDetailsViewModel
        {
            Booking = booking,
            CompletedAt = GetCompletedAt(booking),
            OriginalServiceTotal = originalServiceTotal,
            ApprovedRepairTotal = approvedRepairTotal
        });
    }

    // Purpose:
    // Supports the service history, reminders, notifications, mileage, and feedback workflow by performing the reminders operation and returning a controller-appropriate result.
    //
    // Called by:
    // The GET MVC action for `/CustomerCare/Reminders` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - status (MaintenanceReminderStatus?): An optional filter or state value used to narrow or control the operation.
    // - dueOnly (bool): The value supplied by MVC model binding or by the calling helper.
    // - pageNumber (int): The one-based page number requested for paginated results.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> Reminders(
        MaintenanceReminderStatus? status,
        bool dueOnly = false,
        int pageNumber = 1
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        const int pageSize = 12;
        pageNumber = Math.Max(pageNumber, 1);
        var now = DateTimeOffset.UtcNow;

        var query = GetCustomerReminderQuery(customerUserId);

        if (status.HasValue)
        {
            query = query.Where(reminder =>
                reminder.Status == status.Value
            );
        }

        if (dueOnly)
        {
            query = query.Where(reminder =>
                reminder.Status == MaintenanceReminderStatus.Active &&
                (
                    (reminder.DueDate.HasValue &&
                     reminder.DueDate.Value <= now)
                    ||
                    (reminder.DueMileage.HasValue &&
                     reminder.Vehicle.MileageKm.HasValue &&
                     reminder.Vehicle.MileageKm.Value >=
                        reminder.DueMileage.Value)
                )
            );
        }

        var totalCount = await query.CountAsync(HttpContext.RequestAborted);
        var totalPages = totalCount == 0
            ? 1
            : (int)Math.Ceiling((double)totalCount / pageSize);

        pageNumber = Math.Min(pageNumber, totalPages);

        var reminders = await query
            .OrderBy(reminder =>
                reminder.Status != MaintenanceReminderStatus.Active
            )
            .ThenBy(reminder => reminder.DueDate ?? DateTimeOffset.MaxValue)
            .ThenBy(reminder => reminder.DueMileage ?? int.MaxValue)
            .ThenByDescending(reminder => reminder.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(HttpContext.RequestAborted);

        // Render the MVC view with the prepared model and any validation messages.
        return View(new CustomerRemindersListViewModel
        {
            Reminders = reminders
                .Select(reminder => ToReminderItem(reminder, now))
                .ToList(),
            SelectedStatus = status,
            DueOnly = dueOnly,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    // Purpose:
    // Displays the create reminder page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/CustomerCare/CreateReminder` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> CreateReminder()
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Build the request or view model that forms the boundary between domain data and the user interface.
        var model = new CreateMaintenanceReminderViewModel();
        await PopulateReminderFormOptionsAsync(model, customerUserId);

        // Render the MVC view with the prepared model and any validation messages.
        return View(model);
    }

    // Purpose:
    // Processes the submitted create reminder form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/CustomerCare/CreateReminder` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (CreateMaintenanceReminderViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Validates the submitted view model and redisplays the form when validation fails.
    // 3. Builds or executes Entity Framework queries with the related data needed by the page.
    // 4. Delegates business rules and persistence to the appropriate application service.
    // 5. Persists the validated state changes to the database.
    // 6. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    // - Requests without a usable authenticated user identity are challenged.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateReminder(
        CreateMaintenanceReminderViewModel input
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        var dueDate = ToAutoCareUtcDate(input.DueDate);

        if (input.VehicleId == Guid.Empty)
        {
            ModelState.AddModelError(
                nameof(input.VehicleId),
                "Select a vehicle."
            );
        }

        if (!input.DueDate.HasValue && !input.DueMileage.HasValue)
        {
            ModelState.AddModelError(
                string.Empty,
                "Provide a due date, due mileage, or both."
            );
        }

        if (dueDate.HasValue && dueDate.Value <= DateTimeOffset.UtcNow)
        {
            ModelState.AddModelError(
                nameof(input.DueDate),
                "The due date must be in the future."
            );
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var vehicle = await _context.Vehicles
            .FirstOrDefaultAsync(existingVehicle =>
                existingVehicle.VehicleId == input.VehicleId &&
                existingVehicle.OwnerUserId == customerUserId &&
                existingVehicle.IsActive,
                HttpContext.RequestAborted
            );

        if (vehicle is null)
        {
            ModelState.AddModelError(
                nameof(input.VehicleId),
                "The selected vehicle is unavailable."
            );
        }
        else if (input.DueMileage.HasValue &&
                 vehicle.MileageKm.HasValue &&
                 input.DueMileage.Value <= vehicle.MileageKm.Value)
        {
            ModelState.AddModelError(
                nameof(input.DueMileage),
                "Due mileage must be greater than the vehicle's current mileage."
            );
        }

        if (input.RelatedBookingId.HasValue)
        {
            var relatedBookingExists = await _context.ServiceBookings
                .AsNoTracking()
                .AnyAsync(booking =>
                    booking.BookingId == input.RelatedBookingId.Value &&
                    booking.VehicleId == input.VehicleId &&
                    booking.CustomerUserId == customerUserId &&
                    booking.Status == BookingStatus.Completed,
                    HttpContext.RequestAborted
                );

            if (!relatedBookingExists)
            {
                ModelState.AddModelError(
                    nameof(input.RelatedBookingId),
                    "Choose a completed booking for the selected vehicle."
                );
            }
        }

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            await PopulateReminderFormOptionsAsync(input, customerUserId);
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        var reminder = new MaintenanceReminder
        {
            VehicleId = input.VehicleId,
            CreatedByUserId = customerUserId,
            RelatedBookingId = input.RelatedBookingId,
            Title = input.Title.Trim(),
            Description = NormalizeOptionalValue(input.Description),
            DueDate = dueDate,
            DueMileage = input.DueMileage,
            Status = MaintenanceReminderStatus.Active
        };

        _context.MaintenanceReminders.Add(reminder);
        await _context.SaveChangesAsync(HttpContext.RequestAborted);

        // Store a one-time confirmation message that will be displayed after the redirect.
        TempData["SuccessMessage"] =
            "Maintenance reminder created successfully.";

        // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
        return RedirectToAction(nameof(Reminders));
    }

    // Purpose:
    // Displays the complete reminder page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/CustomerCare/CompleteReminder` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - reminderId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Maps domain records into view models or response structures intended for the user interface.
    // 3. Stores a one-time success or error message for display after navigation.
    // 4. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> CompleteReminder(Guid reminderId)
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        var reminder = await GetCustomerReminderQuery(customerUserId)
            .FirstOrDefaultAsync(existingReminder =>
                existingReminder.MaintenanceReminderId == reminderId,
                HttpContext.RequestAborted
            );

        if (reminder is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (reminder.Status != MaintenanceReminderStatus.Active)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "Only active reminders can be completed.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(nameof(Reminders));
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(new CompleteMaintenanceReminderViewModel
        {
            MaintenanceReminderId = reminder.MaintenanceReminderId,
            Reminder = ToReminderItem(reminder, DateTimeOffset.UtcNow)
        });
    }

    // Purpose:
    // Processes the submitted complete reminder form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/CustomerCare/CompleteReminder` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (CompleteMaintenanceReminderViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Validates the submitted view model and redisplays the form when validation fails.
    // 3. Builds or executes Entity Framework queries with the related data needed by the page.
    // 4. Delegates business rules and persistence to the appropriate application service.
    // 5. Persists the validated state changes to the database.
    // 6. Stores a one-time success or error message for display after navigation.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Requests without a usable authenticated user identity are challenged.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteReminder(
        CompleteMaintenanceReminderViewModel input
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        var reminder = await GetCustomerReminderQuery(
                customerUserId,
                tracking: true
            )
            .FirstOrDefaultAsync(existingReminder =>
                existingReminder.MaintenanceReminderId ==
                    input.MaintenanceReminderId,
                HttpContext.RequestAborted
            );

        if (reminder is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        input.Reminder = ToReminderItem(reminder, DateTimeOffset.UtcNow);

        if (reminder.Status != MaintenanceReminderStatus.Active)
        {
            ModelState.AddModelError(
                string.Empty,
                "Only active reminders can be completed."
            );
        }

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        reminder.Status = MaintenanceReminderStatus.Completed;
        reminder.CompletedByUserId = customerUserId;
        reminder.CompletedAt = DateTimeOffset.UtcNow;
        reminder.CompletionNotes =
            NormalizeOptionalValue(input.CompletionNotes);
        reminder.UpdatedAt = DateTimeOffset.UtcNow;

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        await _context.SaveChangesAsync(HttpContext.RequestAborted);

        // Store a one-time confirmation message that will be displayed after the redirect.
        TempData["SuccessMessage"] =
            "Maintenance reminder marked as completed.";

        return RedirectToAction(nameof(Reminders));
    }

    // Purpose:
    // Processes the submitted dismiss reminder form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/CustomerCare/DismissReminder` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - reminderId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Builds or executes Entity Framework queries with the related data needed by the page.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Persists the validated state changes to the database.
    // 5. Stores a one-time success or error message for display after navigation.
    // 6. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Requests without a usable authenticated user identity are challenged.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DismissReminder(Guid reminderId)
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        var reminder = await GetCustomerReminderQuery(
                customerUserId,
                tracking: true
            )
            .FirstOrDefaultAsync(existingReminder =>
                existingReminder.MaintenanceReminderId == reminderId,
                HttpContext.RequestAborted
            );

        if (reminder is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (reminder.Status != MaintenanceReminderStatus.Active)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "Only active reminders can be dismissed.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(nameof(Reminders));
        }

        reminder.Status = MaintenanceReminderStatus.Dismissed;
        reminder.UpdatedAt = DateTimeOffset.UtcNow;

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        await _context.SaveChangesAsync(HttpContext.RequestAborted);

        // Store a one-time confirmation message that will be displayed after the redirect.
        TempData["SuccessMessage"] =
            "Maintenance reminder dismissed.";

        return RedirectToAction(nameof(Reminders));
    }

    // Purpose:
    // Displays the update mileage page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/CustomerCare/UpdateMileage` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - vehicleId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Builds or executes Entity Framework queries with the related data needed by the page.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> UpdateMileage(Guid vehicleId)
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var vehicle = await _context.Vehicles
            .AsNoTracking()
            .FirstOrDefaultAsync(existingVehicle =>
                existingVehicle.VehicleId == vehicleId &&
                existingVehicle.OwnerUserId == customerUserId &&
                existingVehicle.IsActive,
                HttpContext.RequestAborted
            );

        if (vehicle is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(new UpdateVehicleMileageViewModel
        {
            VehicleId = vehicle.VehicleId,
            RegistrationNumber = vehicle.RegistrationNumber,
            VehicleDescription = BuildVehicleDescription(vehicle),
            CurrentMileageKm = vehicle.MileageKm,
            MileageKm = vehicle.MileageKm ?? 0
        });
    }

    // Purpose:
    // Processes the submitted update mileage form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/CustomerCare/UpdateMileage` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (UpdateVehicleMileageViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Validates the submitted view model and redisplays the form when validation fails.
    // 3. Builds or executes Entity Framework queries with the related data needed by the page.
    // 4. Delegates business rules and persistence to the appropriate application service.
    // 5. Persists the validated state changes to the database.
    // 6. Stores a one-time success or error message for display after navigation.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Requests without a usable authenticated user identity are challenged.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateMileage(
        UpdateVehicleMileageViewModel input
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var vehicle = await _context.Vehicles
            .FirstOrDefaultAsync(existingVehicle =>
                existingVehicle.VehicleId == input.VehicleId &&
                existingVehicle.OwnerUserId == customerUserId &&
                existingVehicle.IsActive,
                HttpContext.RequestAborted
            );

        if (vehicle is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        input.RegistrationNumber = vehicle.RegistrationNumber;
        input.VehicleDescription = BuildVehicleDescription(vehicle);
        input.CurrentMileageKm = vehicle.MileageKm;

        if (vehicle.MileageKm.HasValue &&
            input.MileageKm < vehicle.MileageKm.Value)
        {
            ModelState.AddModelError(
                nameof(input.MileageKm),
                "Vehicle mileage cannot be lower than the recorded mileage."
            );
        }

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        vehicle.MileageKm = input.MileageKm;
        vehicle.MileageUpdatedAt = DateTimeOffset.UtcNow;
        vehicle.UpdatedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync(HttpContext.RequestAborted);

        // Store a one-time confirmation message that will be displayed after the redirect.
        TempData["SuccessMessage"] =
            "Vehicle mileage updated successfully.";

        return RedirectToAction(nameof(Reminders));
    }

    // Purpose:
    // Supports the service history, reminders, notifications, mileage, and feedback workflow by performing the notifications operation and returning a controller-appropriate result.
    //
    // Called by:
    // The GET MVC action for `/CustomerCare/Notifications` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - isRead (bool?): The value supplied by MVC model binding or by the calling helper.
    // - pageNumber (int): The one-based page number requested for paginated results.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Builds or executes Entity Framework queries with the related data needed by the page.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> Notifications(
        bool? isRead,
        int pageNumber = 1
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        const int pageSize = 15;
        pageNumber = Math.Max(pageNumber, 1);

        // Build a scoped Entity Framework query and load only the related data required by this workflow.
        var query = _context.InAppNotifications
            .AsNoTracking()
            .Where(notification =>
                notification.RecipientUserId == customerUserId
            );

        if (isRead.HasValue)
        {
            query = query.Where(notification =>
                notification.IsRead == isRead.Value
            );
        }

        var totalCount = await query.CountAsync(HttpContext.RequestAborted);
        var totalPages = totalCount == 0
            ? 1
            : (int)Math.Ceiling((double)totalCount / pageSize);

        pageNumber = Math.Min(pageNumber, totalPages);

        var notifications = await query
            .OrderByDescending(notification => notification.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(HttpContext.RequestAborted);

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var unreadCount = await _context.InAppNotifications
            .AsNoTracking()
            .CountAsync(notification =>
                notification.RecipientUserId == customerUserId &&
                !notification.IsRead,
                HttpContext.RequestAborted
            );

        // Render the MVC view with the prepared model and any validation messages.
        return View(new CustomerNotificationsViewModel
        {
            Notifications = notifications,
            SelectedIsRead = isRead,
            UnreadCount = unreadCount,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    // Purpose:
    // Processes the submitted mark notification read form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/CustomerCare/MarkNotificationRead` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - notificationId (Guid): The identifier used to locate and scope the relevant application record.
    // - isRead (bool?): The value supplied by MVC model binding or by the calling helper.
    // - pageNumber (int): The one-based page number requested for paginated results.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Builds or executes Entity Framework queries with the related data needed by the page.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Persists the validated state changes to the database.
    // 5. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Requests without a usable authenticated user identity are challenged.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNotificationRead(
        Guid notificationId,
        bool? isRead,
        int pageNumber = 1
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var notification = await _context.InAppNotifications
            .FirstOrDefaultAsync(existingNotification =>
                existingNotification.InAppNotificationId == notificationId &&
                existingNotification.RecipientUserId == customerUserId,
                HttpContext.RequestAborted
            );

        if (notification is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTimeOffset.UtcNow;

            await _context.SaveChangesAsync(HttpContext.RequestAborted);
        }

        // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
        return RedirectToAction(
            nameof(Notifications),
            new
            {
                isRead,
                pageNumber
            }
        );
    }

    // Purpose:
    // Processes the submitted mark all notifications read form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/CustomerCare/MarkAllNotificationsRead` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Builds or executes Entity Framework queries with the related data needed by the page.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Persists the validated state changes to the database.
    // 5. Stores a one-time success or error message for display after navigation.
    // 6. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Requests without a usable authenticated user identity are challenged.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllNotificationsRead()
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var unreadNotifications = await _context.InAppNotifications
            .Where(notification =>
                notification.RecipientUserId == customerUserId &&
                !notification.IsRead
            )
            .ToListAsync(HttpContext.RequestAborted);

        foreach (var notification in unreadNotifications)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTimeOffset.UtcNow;
        }

        if (unreadNotifications.Count > 0)
        {
            await _context.SaveChangesAsync(HttpContext.RequestAborted);
        }

        // Store a one-time confirmation message that will be displayed after the redirect.
        TempData["SuccessMessage"] =
            "All notifications marked as read.";

        // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
        return RedirectToAction(nameof(Notifications));
    }

    // Purpose:
    // Supports the service history, reminders, notifications, mileage, and feedback workflow by performing the feedback operation and returning a controller-appropriate result.
    //
    // Called by:
    // The GET MVC action for `/CustomerCare/Feedback` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Builds or executes Entity Framework queries with the related data needed by the page.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> Feedback()
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var feedbacks = await _context.ServiceFeedbacks
            .AsNoTracking()
            .Include(feedback => feedback.Booking)
                .ThenInclude(booking => booking.Vehicle)
            .Where(feedback => feedback.CustomerUserId == customerUserId)
            .OrderByDescending(feedback => feedback.UpdatedAt)
            .ToListAsync(HttpContext.RequestAborted);

        var eligibleBookings = await _context.ServiceBookings
            .AsNoTracking()
            .Include(booking => booking.Vehicle)
            .Where(booking =>
                booking.CustomerUserId == customerUserId &&
                booking.Status == BookingStatus.Completed &&
                booking.Feedback == null
            )
            .OrderByDescending(booking => booking.UpdatedAt)
            .ToListAsync(HttpContext.RequestAborted);

        // Render the MVC view with the prepared model and any validation messages.
        return View(new CustomerFeedbackListViewModel
        {
            Feedbacks = feedbacks,
            EligibleBookings = eligibleBookings
        });
    }

    // Purpose:
    // Displays the create feedback page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/CustomerCare/CreateFeedback` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Stores a one-time success or error message for display after navigation.
    // 3. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> CreateFeedback(Guid bookingId)
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        var booking = await GetEligibleFeedbackBookingAsync(
            bookingId,
            customerUserId
        );

        if (booking is null)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "Feedback is available only for a completed booking without existing feedback.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(nameof(Feedback));
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(BuildFeedbackForm(booking));
    }

    // Purpose:
    // Processes the submitted create feedback form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/CustomerCare/CreateFeedback` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (CustomerFeedbackFormViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Validates the submitted view model and redisplays the form when validation fails.
    // 3. Builds or executes Entity Framework queries with the related data needed by the page.
    // 4. Delegates business rules and persistence to the appropriate application service.
    // 5. Persists the validated state changes to the database.
    // 6. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    // - Requests without a usable authenticated user identity are challenged.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateFeedback(
        CustomerFeedbackFormViewModel input
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        var booking = await GetEligibleFeedbackBookingAsync(
            input.BookingId,
            customerUserId
        );

        if (booking is null)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "This booking is no longer eligible for feedback.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(nameof(Feedback));
        }

        input.BookingReference = booking.BookingReference;
        input.VehicleRegistrationNumber =
            booking.Vehicle.RegistrationNumber;

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        _context.ServiceFeedbacks.Add(new ServiceFeedback
        {
            BookingId = booking.BookingId,
            CustomerUserId = customerUserId,
            Rating = input.Rating,
            Comments = NormalizeOptionalValue(input.Comments)
        });

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        await _context.SaveChangesAsync(HttpContext.RequestAborted);

        TempData["SuccessMessage"] =
            "Thank you. Your service feedback was submitted.";

        return RedirectToAction(nameof(Feedback));
    }

    // Purpose:
    // Displays the edit feedback page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/CustomerCare/EditFeedback` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - feedbackId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> EditFeedback(Guid feedbackId)
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        var feedback = await GetCustomerFeedbackAsync(
            feedbackId,
            customerUserId
        );

        if (feedback is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(new CustomerFeedbackFormViewModel
        {
            ServiceFeedbackId = feedback.ServiceFeedbackId,
            BookingId = feedback.BookingId,
            BookingReference = feedback.Booking.BookingReference,
            VehicleRegistrationNumber =
                feedback.Booking.Vehicle.RegistrationNumber,
            Rating = feedback.Rating,
            Comments = feedback.Comments
        });
    }

    // Purpose:
    // Processes the submitted edit feedback form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/CustomerCare/EditFeedback` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (CustomerFeedbackFormViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Validates the submitted view model and redisplays the form when validation fails.
    // 3. Builds or executes Entity Framework queries with the related data needed by the page.
    // 4. Delegates business rules and persistence to the appropriate application service.
    // 5. Persists the validated state changes to the database.
    // 6. Stores a one-time success or error message for display after navigation.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Requests without a usable authenticated user identity are challenged.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditFeedback(
        CustomerFeedbackFormViewModel input
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        if (!input.ServiceFeedbackId.HasValue)
        {
            return BadRequest();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var feedback = await _context.ServiceFeedbacks
            .Include(existingFeedback => existingFeedback.Booking)
                .ThenInclude(booking => booking.Vehicle)
            .FirstOrDefaultAsync(existingFeedback =>
                existingFeedback.ServiceFeedbackId ==
                    input.ServiceFeedbackId.Value &&
                existingFeedback.CustomerUserId == customerUserId,
                HttpContext.RequestAborted
            );

        if (feedback is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        input.BookingId = feedback.BookingId;
        input.BookingReference = feedback.Booking.BookingReference;
        input.VehicleRegistrationNumber =
            feedback.Booking.Vehicle.RegistrationNumber;

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        feedback.Rating = input.Rating;
        feedback.Comments = NormalizeOptionalValue(input.Comments);
        feedback.UpdatedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync(HttpContext.RequestAborted);

        // Store a one-time confirmation message that will be displayed after the redirect.
        TempData["SuccessMessage"] =
            "Service feedback updated.";

        return RedirectToAction(nameof(Feedback));
    }

    // Purpose:
    // Supports the service history, reminders, notifications, mileage, and feedback workflow by performing the get customer reminder query operation and returning a controller-appropriate result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - customerUserId (string): The identifier used to locate and scope the relevant application record.
    // - tracking (bool): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private IQueryable<MaintenanceReminder> GetCustomerReminderQuery(
        string customerUserId,
        bool tracking = false
    )
    {
        // Build a scoped Entity Framework query and load only the related data required by this workflow.
        var query = _context.MaintenanceReminders
            .Include(reminder => reminder.Vehicle)
            .Include(reminder => reminder.RelatedBooking)
            .Where(reminder =>
                reminder.Vehicle.OwnerUserId == customerUserId
            );

        return tracking ? query : query.AsNoTracking();
    }

    private async Task<IReadOnlyList<CustomerVehicleHistoryOptionViewModel>>
        GetVehicleOptionsAsync(string customerUserId)
    {
        return await _context.Vehicles
            .AsNoTracking()
            .Where(vehicle =>
                vehicle.OwnerUserId == customerUserId &&
                vehicle.IsActive
            )
            .OrderBy(vehicle => vehicle.RegistrationNumber)
            .Select(vehicle => new CustomerVehicleHistoryOptionViewModel
            {
                VehicleId = vehicle.VehicleId,
                RegistrationNumber = vehicle.RegistrationNumber,
                DisplayName =
                    vehicle.Manufacturer + " " + vehicle.Model,
                MileageKm = vehicle.MileageKm
            })
            .ToListAsync(HttpContext.RequestAborted);
    }

    // Purpose:
    // Populates the reminder form options  with related data and display values required by the form or page.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - model (CreateMaintenanceReminderViewModel): The submitted or prepared model containing the values required by the operation.
    // - customerUserId (string): The identifier used to locate and scope the relevant application record.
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
    private async Task PopulateReminderFormOptionsAsync(
        CreateMaintenanceReminderViewModel model,
        string customerUserId
    )
    {
        model.Vehicles = await GetVehicleOptionsAsync(customerUserId);

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        model.CompletedBookings = await _context.ServiceBookings
            .AsNoTracking()
            .Include(booking => booking.Vehicle)
            .Include(booking => booking.ProgressUpdates)
            .Where(booking =>
                booking.CustomerUserId == customerUserId &&
                booking.Status == BookingStatus.Completed
            )
            .OrderByDescending(booking => booking.UpdatedAt)
            .Select(booking => new CustomerCompletedBookingOptionViewModel
            {
                BookingId = booking.BookingId,
                VehicleId = booking.VehicleId,
                BookingReference = booking.BookingReference,
                VehicleRegistrationNumber =
                    booking.Vehicle.RegistrationNumber,
                CompletedAt = booking.ProgressUpdates
                    .Where(update =>
                        update.Status == BookingStatus.Completed
                    )
                    .OrderByDescending(update => update.CreatedAt)
                    .Select(update => update.CreatedAt)
                    .FirstOrDefault()
            })
            .ToListAsync(HttpContext.RequestAborted);
    }

    // Purpose:
    // Loads the eligible feedback booking data needed by the surrounding service history, reminders, notifications, mileage, and feedback workflow.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    // - customerUserId (string): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    // 2. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task<ServiceBooking?> GetEligibleFeedbackBookingAsync(
        Guid bookingId,
        string customerUserId
    )
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        return await _context.ServiceBookings
            .AsNoTracking()
            .Include(booking => booking.Vehicle)
            .Include(booking => booking.Feedback)
            .FirstOrDefaultAsync(booking =>
                booking.BookingId == bookingId &&
                booking.CustomerUserId == customerUserId &&
                booking.Status == BookingStatus.Completed &&
                booking.Feedback == null,
                HttpContext.RequestAborted
            );
    }

    // Purpose:
    // Loads the customer feedback data needed by the surrounding service history, reminders, notifications, mileage, and feedback workflow.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - feedbackId (Guid): The identifier used to locate and scope the relevant application record.
    // - customerUserId (string): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    // 2. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task<ServiceFeedback?> GetCustomerFeedbackAsync(
        Guid feedbackId,
        string customerUserId
    )
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        return await _context.ServiceFeedbacks
            .AsNoTracking()
            .Include(feedback => feedback.Booking)
                .ThenInclude(booking => booking.Vehicle)
            .FirstOrDefaultAsync(feedback =>
                feedback.ServiceFeedbackId == feedbackId &&
                feedback.CustomerUserId == customerUserId,
                HttpContext.RequestAborted
            );
    }

    // Purpose:
    // Maps internal application data into the history item required by the controller or view.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - booking (ServiceBooking): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static CustomerServiceHistoryItemViewModel ToHistoryItem(
        ServiceBooking booking
    )
    {
        var originalServiceTotal = booking.BookingServiceItems.Sum(
            item => item.BasePriceAtBooking
        );

        var approvedRepairTotal =
            GetApprovedRepairItems(booking).Sum(
                item => item.EstimatedLineTotal
            );

        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new CustomerServiceHistoryItemViewModel
        {
            BookingId = booking.BookingId,
            BookingReference = booking.BookingReference,
            VehicleRegistrationNumber =
                booking.Vehicle.RegistrationNumber,
            AppointmentAt =
                booking.ScheduledAppointmentAt ??
                booking.RequestedAppointmentAt,
            CompletedAt = GetCompletedAt(booking),
            Status = booking.Status,
            OriginalServiceTotal = originalServiceTotal,
            ApprovedRepairTotal = approvedRepairTotal,
            HasInvoice = booking.Invoice is not null,
            InvoiceStatus = booking.Invoice?.Status,
            HasFeedback = booking.Feedback is not null,
            FeedbackRating = booking.Feedback?.Rating,
            ServiceNames = booking.BookingServiceItems
                .OrderBy(item => item.ServiceNameSnapshot)
                .Select(item => item.ServiceNameSnapshot)
                .ToList()
        };
    }

    // Purpose:
    // Maps internal application data into the reminder item required by the controller or view.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - reminder (MaintenanceReminder): The value supplied by MVC model binding or by the calling helper.
    // - now (DateTimeOffset): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static CustomerReminderItemViewModel ToReminderItem(
        MaintenanceReminder reminder,
        DateTimeOffset now
    )
    {
        var isActive =
            reminder.Status == MaintenanceReminderStatus.Active;

        var isDueByDate = isActive &&
            reminder.DueDate.HasValue &&
            reminder.DueDate.Value <= now;

        var isDueByMileage = isActive &&
            reminder.DueMileage.HasValue &&
            reminder.Vehicle.MileageKm.HasValue &&
            reminder.Vehicle.MileageKm.Value >=
                reminder.DueMileage.Value;

        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new CustomerReminderItemViewModel
        {
            MaintenanceReminderId = reminder.MaintenanceReminderId,
            VehicleId = reminder.VehicleId,
            VehicleRegistrationNumber =
                reminder.Vehicle.RegistrationNumber,
            CurrentMileageKm = reminder.Vehicle.MileageKm,
            Title = reminder.Title,
            Description = reminder.Description,
            DueDate = reminder.DueDate,
            DueMileage = reminder.DueMileage,
            Status = reminder.Status,
            IsDue = isDueByDate || isDueByMileage,
            IsDueByDate = isDueByDate,
            IsDueByMileage = isDueByMileage,
            RelatedBookingId = reminder.RelatedBookingId,
            RelatedBookingReference =
                reminder.RelatedBooking?.BookingReference,
            CompletedAt = reminder.CompletedAt,
            CompletionNotes = reminder.CompletionNotes
        };
    }

    private static IEnumerable<AdditionalRepairRecommendationItem>
        GetApprovedRepairItems(ServiceBooking booking)
    {
        return booking.AdditionalRepairRecommendations
            .Where(recommendation =>
                recommendation.Status ==
                    AdditionalRepairRecommendationStatus.Approved
            )
            .SelectMany(recommendation => recommendation.Items);
    }

    // Purpose:
    // Supports the service history, reminders, notifications, mileage, and feedback workflow by performing the get completed at operation and returning a controller-appropriate result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - booking (ServiceBooking): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static DateTimeOffset GetCompletedAt(ServiceBooking booking)
    {
        return booking.ProgressUpdates
            .Where(update => update.Status == BookingStatus.Completed)
            .OrderByDescending(update => update.CreatedAt)
            .Select(update => update.CreatedAt)
            .FirstOrDefault(booking.UpdatedAt);
    }

    // Purpose:
    // Builds a feedback form object from existing domain data so the caller can render or return a consistent result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - booking (ServiceBooking): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static CustomerFeedbackFormViewModel BuildFeedbackForm(
        ServiceBooking booking
    )
    {
        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new CustomerFeedbackFormViewModel
        {
            BookingId = booking.BookingId,
            BookingReference = booking.BookingReference,
            VehicleRegistrationNumber =
                booking.Vehicle.RegistrationNumber,
            Rating = 5
        };
    }

    // Purpose:
    // Maps internal application data into the auto care utc date required by the controller or view.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - value (DateTime?): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static DateTimeOffset? ToAutoCareUtcDate(DateTime? value)
    {
        if (!value.HasValue)
        {
            return null;
        }

        return AutoCareTime.FromAutoCareDate(
            DateOnly.FromDateTime(value.Value)
        );
    }

    // Purpose:
    // Builds a vehicle description object from existing domain data so the caller can render or return a consistent result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - vehicle (Vehicle): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static string BuildVehicleDescription(Vehicle vehicle)
    {
        var modelYear = vehicle.ModelYear.HasValue
            ? $" ({vehicle.ModelYear.Value})"
            : string.Empty;

        return $"{vehicle.Manufacturer} {vehicle.Model}{modelYear}";
    }

    // Purpose:
    // Normalizes optional user-entered text so blank values and surrounding whitespace are handled consistently before validation or persistence.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - value (string?): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static string? NormalizeOptionalValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    // Purpose:
    // Reads the authenticated Identity user identifier from the current claims principal so subsequent operations can enforce authorization and ownership.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private string? GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}
