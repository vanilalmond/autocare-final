using AutoCare.Common.Constants;
using AutoCare.Common.Time;
using AutoCare.DTOs.RescheduleRequests;
using AutoCare.Models;
using AutoCare.Models.Enums;
using AutoCare.Services;
using AutoCare.ViewModels.Bookings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AutoCare.Controllers;

// This MVC controller provides customer booking pages. It coordinates booking creation, cancellation, rescheduling, and request history.
// Access is intended for Customer users where authorization is declared. The controller keeps HTTP and view concerns here while delegating reusable business rules to services or carefully scoped Entity Framework queries.
// Actions return views, redirects, challenges, or not-found results without exposing internal database details.
[Authorize(Roles = AppRoles.Customer)]
public class CustomerBookingsController : Controller
{
    private readonly ICustomerBookingService _bookingService;
    private readonly ICustomerBookingRescheduleService _rescheduleService;

    // Purpose:
    // Creates the controller and stores the dependencies required to serve its booking creation, cancellation, rescheduling, and request history actions.
    //
    // Used by:
    // ASP.NET Core dependency injection when the MVC controller is instantiated.
    //
    // Inputs:
    // - bookingService (ICustomerBookingService): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    // - rescheduleService (ICustomerBookingRescheduleService): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    public CustomerBookingsController(
        ICustomerBookingService bookingService,
        ICustomerBookingRescheduleService rescheduleService
    )
    {
        _bookingService = bookingService;
        _rescheduleService = rescheduleService;
    }

    // Purpose:
    // Displays the main booking creation, cancellation, rescheduling, and request history page, applying any available filters and pagination before rendering the view.
    //
    // Called by:
    // The GET MVC action for `/CustomerBookings/Index` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (customerUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var bookings = await _bookingService.GetMyBookingsAsync(
            customerUserId,
            HttpContext.RequestAborted
        );

        // Render the MVC view with the prepared model and any validation messages.
        return View(bookings);
    }

    // Purpose:
    // Loads and displays the detailed record required by the booking creation, cancellation, rescheduling, and request history workflow.
    //
    // Called by:
    // The GET MVC action for `/CustomerBookings/Details` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Maps domain records into view models or response structures intended for the user interface.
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
    public async Task<IActionResult> Details(Guid bookingId)
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (customerUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var booking = await _bookingService.GetMyBookingAsync(
            bookingId,
            customerUserId,
            HttpContext.RequestAborted
        );

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        var rescheduleRequests = await _rescheduleService.GetMyRequestsAsync(
            customerUserId,
            HttpContext.RequestAborted
        );

        // Build the request or view model that forms the boundary between domain data and the user interface.
        var model = new CustomerBookingDetailsViewModel
        {
            Booking = booking,
            RescheduleRequests = rescheduleRequests
                .Where(request => request.BookingId == bookingId)
                .OrderByDescending(request => request.UpdatedAt)
                .ThenByDescending(request => request.CreatedAt)
                .ToList()
        };

        // Render the MVC view with the prepared model and any validation messages.
        return View(model);
    }

    // Purpose:
    // Displays the create page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/CustomerBookings/Create` under conventional controller routing.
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
    public async Task<IActionResult> Create()
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (customerUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Build the request or view model that forms the boundary between domain data and the user interface.
        var model = new CreateCustomerBookingViewModel
        {
            RequestedAppointmentAt =
                DateTimeOffset.UtcNow
                    .AddDays(1)
                    .ToAutoCareLocalDateTime()
        };

        await PopulateCreationOptionsAsync(model, customerUserId);

        // Render the MVC view with the prepared model and any validation messages.
        return View(model);
    }

    // Purpose:
    // Processes the submitted create form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/CustomerBookings/Create` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (CreateCustomerBookingViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Validates the submitted view model and redisplays the form when validation fails.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Maps domain records into view models or response structures intended for the user interface.
    // 5. Stores a one-time success or error message for display after navigation.
    // 6. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    // - Requests without a usable authenticated user identity are challenged.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateCustomerBookingViewModel input
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (customerUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            await PopulateCreationOptionsAsync(input, customerUserId);
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _bookingService.CreateAsync(
                customerUserId,
                input.ToRequest(),
                HttpContext.RequestAborted
            );

            if (!result.Succeeded)
            {
                AddBookingFailureError(result.Failure);
                await PopulateCreationOptionsAsync(input, customerUserId);
                return View(input);
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] =
                $"Booking {result.Booking!.BookingReference} was created successfully.";

            return RedirectToAction(
                nameof(Details),
                new { bookingId = result.Booking.BookingId }
            );
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The booking could not be saved. Please try again."
            );

            await PopulateCreationOptionsAsync(input, customerUserId);
            return View(input);
        }
    }

    // Purpose:
    // Checks whether the current data satisfies the rules represented by cancel.
    //
    // Called by:
    // The GET MVC action for `/CustomerBookings/Cancel` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Maps domain records into view models or response structures intended for the user interface.
    // 4. Stores a one-time success or error message for display after navigation.
    // 5. Redirects after success or a workflow-state change to prevent duplicate form submission.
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
    public async Task<IActionResult> Cancel(Guid bookingId)
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (customerUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var booking = await _bookingService.GetMyBookingAsync(
            bookingId,
            customerUserId,
            HttpContext.RequestAborted
        );

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (!CanCancelOrReschedule(booking))
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "This booking can no longer be cancelled.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { bookingId }
            );
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(ToCancelViewModel(booking));
    }

    // Purpose:
    // Checks whether the current data satisfies the rules represented by cancel.
    //
    // Called by:
    // The POST MVC action for `/CustomerBookings/Cancel` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (CancelCustomerBookingViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Validates the submitted view model and redisplays the form when validation fails.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Stores a one-time success or error message for display after navigation.
    // 5. Redirects after success or a workflow-state change to prevent duplicate form submission.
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
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(
        CancelCustomerBookingViewModel input
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (customerUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            await PopulateCancelDetailsAsync(input, customerUserId);
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _bookingService.CancelAsync(
                input.BookingId,
                customerUserId,
                input.CancellationReason,
                HttpContext.RequestAborted
            );

            if (!result.Succeeded)
            {
                if (result.Failure ==
                    CustomerBookingFailure.BookingNotFound)
                {
                    // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
                    return NotFound();
                }

                AddBookingFailureError(result.Failure);
                await PopulateCancelDetailsAsync(input, customerUserId);
                return View(input);
            }

            TempData["SuccessMessage"] =
                $"Booking {result.Booking!.BookingReference} was cancelled.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The booking could not be cancelled. Please try again."
            );

            await PopulateCancelDetailsAsync(input, customerUserId);
            return View(input);
        }
    }

    // Purpose:
    // Displays the reschedule page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/CustomerBookings/Reschedule` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Maps domain records into view models or response structures intended for the user interface.
    // 4. Stores a one-time success or error message for display after navigation.
    // 5. Redirects after success or a workflow-state change to prevent duplicate form submission.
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
    public async Task<IActionResult> Reschedule(Guid bookingId)
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (customerUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var booking = await _bookingService.GetMyBookingAsync(
            bookingId,
            customerUserId,
            HttpContext.RequestAborted
        );

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (!CanCancelOrReschedule(booking))
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "This booking can no longer be rescheduled.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { bookingId }
            );
        }

        var pendingRequest = await GetLatestPendingRescheduleRequestAsync(
            bookingId,
            customerUserId
        );

        // Render the MVC view with the prepared model and any validation messages.
        return View(ToRescheduleViewModel(booking, pendingRequest));
    }

    // Purpose:
    // Processes the submitted reschedule form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/CustomerBookings/Reschedule` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (CreateCustomerRescheduleRequestViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Validates the submitted view model and redisplays the form when validation fails.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Maps domain records into view models or response structures intended for the user interface.
    // 5. Stores a one-time success or error message for display after navigation.
    // 6. Redirects after success or a workflow-state change to prevent duplicate form submission.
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
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(
        CreateCustomerRescheduleRequestViewModel input
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (customerUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            await PopulateRescheduleDetailsAsync(input, customerUserId);
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _rescheduleService.CreateAsync(
                input.BookingId,
                customerUserId,
                new CreateBookingRescheduleRequest
                {
                    RequestedAppointmentAt =
                        AutoCareTime.FromAutoCareLocalDateTime(
                            input.RequestedAppointmentAt!.Value
                        ),
                    CustomerReason = input.CustomerReason
                },
                HttpContext.RequestAborted
            );

            if (!result.Succeeded)
            {
                if (result.Failure ==
                    CustomerBookingRescheduleFailure.BookingNotFound)
                {
                    // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
                    return NotFound();
                }

                AddRescheduleFailureError(result.Failure);
                await PopulateRescheduleDetailsAsync(input, customerUserId);
                return View(input);
            }

            TempData["SuccessMessage"] =
                "Your reschedule request was submitted for administrator review.";

            return RedirectToAction(
                nameof(Details),
                new { bookingId = input.BookingId }
            );
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The reschedule request could not be saved. Please try again."
            );

            await PopulateRescheduleDetailsAsync(input, customerUserId);
            return View(input);
        }
    }

    // Purpose:
    // Supports the booking creation, cancellation, rescheduling, and request history workflow by performing the reschedule requests operation and returning a controller-appropriate result.
    //
    // Called by:
    // The GET MVC action for `/CustomerBookings/RescheduleRequests` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> RescheduleRequests()
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (customerUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var requests = await _rescheduleService.GetMyRequestsAsync(
            customerUserId,
            HttpContext.RequestAborted
        );

        // Render the MVC view with the prepared model and any validation messages.
        return View(requests);
    }

    // Purpose:
    // Checks whether the current data satisfies the rules represented by cancel reschedule request.
    //
    // Called by:
    // The POST MVC action for `/CustomerBookings/CancelRescheduleRequest` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - requestId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Stores a one-time success or error message for display after navigation.
    // 4. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Requests without a usable authenticated user identity are challenged.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelRescheduleRequest(
        Guid requestId
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (customerUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _rescheduleService.CancelAsync(
                requestId,
                customerUserId,
                HttpContext.RequestAborted
            );

            if (!result.Succeeded)
            {
                // Store a one-time user-facing message explaining why the requested workflow could not continue.
                TempData["ErrorMessage"] = result.Failure switch
                {
                    CustomerBookingRescheduleFailure
                        .RescheduleRequestNotFound =>
                        "The reschedule request was not found.",

                    CustomerBookingRescheduleFailure
                        .RescheduleRequestCannotBeCancelled =>
                        "Only pending reschedule requests can be cancelled.",

                    _ => "The reschedule request could not be cancelled."
                };

                // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
                return RedirectToAction(nameof(RescheduleRequests));
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] =
                "The reschedule request was cancelled.";

            return RedirectToAction(nameof(RescheduleRequests));
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] =
                "The reschedule request could not be cancelled. Please try again.";

            return RedirectToAction(nameof(RescheduleRequests));
        }
    }

    // Purpose:
    // Populates the creation options  with related data and display values required by the form or page.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - model (CreateCustomerBookingViewModel): The submitted or prepared model containing the values required by the operation.
    // - customerUserId (string): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task PopulateCreationOptionsAsync(
        CreateCustomerBookingViewModel model,
        string customerUserId
    )
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var data = await _bookingService.GetCreationDataAsync(
            customerUserId,
            HttpContext.RequestAborted
        );

        model.Vehicles = data.Vehicles;
        model.ServiceCentres = data.ServiceCentres;
        model.ServiceTypes = data.ServiceTypes;
    }

    // Purpose:
    // Populates the cancel details  with related data and display values required by the form or page.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - model (CancelCustomerBookingViewModel): The submitted or prepared model containing the values required by the operation.
    // - customerUserId (string): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task PopulateCancelDetailsAsync(
        CancelCustomerBookingViewModel model,
        string customerUserId
    )
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var booking = await _bookingService.GetMyBookingAsync(
            model.BookingId,
            customerUserId,
            HttpContext.RequestAborted
        );

        if (booking is null)
        {
            return;
        }

        model.BookingReference = booking.BookingReference;
        model.VehicleRegistrationNumber =
            booking.Vehicle?.RegistrationNumber ?? string.Empty;
        model.AppointmentAt =
            booking.ScheduledAppointmentAt ??
            booking.RequestedAppointmentAt;
    }

    // Purpose:
    // Populates the reschedule details  with related data and display values required by the form or page.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - model (CreateCustomerRescheduleRequestViewModel): The submitted or prepared model containing the values required by the operation.
    // - customerUserId (string): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task PopulateRescheduleDetailsAsync(
        CreateCustomerRescheduleRequestViewModel model,
        string customerUserId
    )
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var booking = await _bookingService.GetMyBookingAsync(
            model.BookingId,
            customerUserId,
            HttpContext.RequestAborted
        );

        if (booking is null)
        {
            return;
        }

        model.BookingReference = booking.BookingReference;
        model.VehicleRegistrationNumber =
            booking.Vehicle?.RegistrationNumber ?? string.Empty;
        model.CurrentAppointmentAt =
            booking.ScheduledAppointmentAt ??
            booking.RequestedAppointmentAt;

        var pendingRequest = await GetLatestPendingRescheduleRequestAsync(
            model.BookingId,
            customerUserId
        );

        model.PendingRescheduleAppointmentAt =
            pendingRequest?.RequestedAppointmentAt;
    }

    private async Task<BookingRescheduleRequest?>
        GetLatestPendingRescheduleRequestAsync(
            Guid bookingId,
            string customerUserId
        )
    {
        var requests = await _rescheduleService.GetMyRequestsAsync(
            customerUserId,
            HttpContext.RequestAborted
        );

        return requests
            .Where(request =>
                request.BookingId == bookingId &&
                request.Status == BookingRescheduleRequestStatus.Pending
            )
            .OrderByDescending(request => request.UpdatedAt)
            .ThenByDescending(request => request.CreatedAt)
            .FirstOrDefault();
    }

    // Purpose:
    // Translates a service-layer failure into user-facing ModelState errors while keeping controller error handling consistent.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - failure (CustomerBookingFailure): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    private void AddBookingFailureError(CustomerBookingFailure failure)
    {
        switch (failure)
        {
            case CustomerBookingFailure.VehicleNotFound:
                ModelState.AddModelError(
                    nameof(CreateCustomerBookingViewModel.VehicleId),
                    "The selected vehicle is unavailable."
                );
                break;

            case CustomerBookingFailure.ServiceCentreRequired:
            case CustomerBookingFailure.InvalidServiceCentre:
                ModelState.AddModelError(
                    nameof(CreateCustomerBookingViewModel.ServiceCentreId),
                    "The selected service centre is unavailable."
                );
                break;

            case CustomerBookingFailure.NoServiceSelected:
            case CustomerBookingFailure.DuplicateServiceSelection:
            case CustomerBookingFailure.InvalidServiceSelection:
                ModelState.AddModelError(
                    nameof(CreateCustomerBookingViewModel.SelectedServiceTypeIds),
                    "Select one or more available services without duplicates."
                );
                break;

            case CustomerBookingFailure.InvalidAppointmentTime:
                ModelState.AddModelError(
                    nameof(CreateCustomerBookingViewModel.RequestedAppointmentAt),
                    "Select a future appointment date and time."
                );
                break;

            case CustomerBookingFailure.InvalidCancellationReason:
                ModelState.AddModelError(
                    nameof(CancelCustomerBookingViewModel.CancellationReason),
                    "Provide a cancellation reason with at least 5 characters."
                );
                break;

            case CustomerBookingFailure.BookingCannotBeCancelled:
                ModelState.AddModelError(
                    string.Empty,
                    "Only pending or confirmed bookings can be cancelled."
                );
                break;

            default:
                ModelState.AddModelError(
                    string.Empty,
                    "The booking operation could not be completed."
                );
                break;
        }
    }

    // Purpose:
    // Translates a service-layer failure into user-facing ModelState errors while keeping controller error handling consistent.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - failure (CustomerBookingRescheduleFailure): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    private void AddRescheduleFailureError(
        CustomerBookingRescheduleFailure failure
    )
    {
        switch (failure)
        {
            case CustomerBookingRescheduleFailure
                .InvalidRequestedAppointment:
                ModelState.AddModelError(
                    nameof(
                        CreateCustomerRescheduleRequestViewModel
                            .RequestedAppointmentAt
                    ),
                    "Select a future appointment date and time."
                );
                break;

            case CustomerBookingRescheduleFailure
                .SameAppointmentRequested:
                ModelState.AddModelError(
                    nameof(
                        CreateCustomerRescheduleRequestViewModel
                            .RequestedAppointmentAt
                    ),
                    "Choose a different appointment from the current booking time."
                );
                break;

            case CustomerBookingRescheduleFailure
                .PendingRescheduleRequestExists:
                ModelState.AddModelError(
                    string.Empty,
                    "A reschedule request is already pending for this booking."
                );
                break;

            case CustomerBookingRescheduleFailure
                .BookingCannotBeRescheduled:
                ModelState.AddModelError(
                    string.Empty,
                    "Only pending or confirmed bookings can be rescheduled."
                );
                break;

            default:
                ModelState.AddModelError(
                    string.Empty,
                    "The reschedule request could not be completed."
                );
                break;
        }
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

    // Purpose:
    // Checks whether the current data satisfies the rules represented by can cancel or reschedule.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - booking (ServiceBooking): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static bool CanCancelOrReschedule(ServiceBooking booking)
    {
        return booking.Status is BookingStatus.Pending
            or BookingStatus.Confirmed;
    }

    // Purpose:
    // Maps internal application data into the cancel view model required by the controller or view.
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
    private static CancelCustomerBookingViewModel ToCancelViewModel(
        ServiceBooking booking
    )
    {
        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new CancelCustomerBookingViewModel
        {
            BookingId = booking.BookingId,
            BookingReference = booking.BookingReference,
            VehicleRegistrationNumber =
                booking.Vehicle?.RegistrationNumber ?? string.Empty,
            AppointmentAt =
                booking.ScheduledAppointmentAt ??
                booking.RequestedAppointmentAt
        };
    }

    private static CreateCustomerRescheduleRequestViewModel
        ToRescheduleViewModel(
            ServiceBooking booking,
            BookingRescheduleRequest? pendingRequest
        )
    {
        return new CreateCustomerRescheduleRequestViewModel
        {
            BookingId = booking.BookingId,
            BookingReference = booking.BookingReference,
            VehicleRegistrationNumber =
                booking.Vehicle?.RegistrationNumber ?? string.Empty,
            CurrentAppointmentAt =
                booking.ScheduledAppointmentAt ??
                booking.RequestedAppointmentAt,
            PendingRescheduleAppointmentAt =
                pendingRequest?.RequestedAppointmentAt,
            RequestedAppointmentAt =
                (pendingRequest?.RequestedAppointmentAt ??
                 DateTimeOffset.UtcNow.AddDays(1))
                    .ToAutoCareLocalDateTime(),
            CustomerReason = pendingRequest?.CustomerReason
        };
    }
}
