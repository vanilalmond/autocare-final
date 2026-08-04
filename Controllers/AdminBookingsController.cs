using AutoCare.Common.Constants;
using AutoCare.Common.Time;
using AutoCare.DTOs.AdminBookings;
using AutoCare.Models;
using AutoCare.Models.Enums;
using AutoCare.Services;
using AutoCare.ViewModels.AdminBookings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Claims;

namespace AutoCare.Controllers;

// This MVC controller provides administrator booking-management pages. It coordinates booking records, confirmation, rejection, rescheduling, and mechanic assignment.
// Access is intended for Admin users where authorization is declared. The controller keeps HTTP and view concerns here while delegating reusable business rules to services or carefully scoped Entity Framework queries.
// Actions return views, redirects, challenges, or not-found results without exposing internal database details.
[Authorize(Roles = AppRoles.Admin)]
public class AdminBookingsController : Controller
{
    private readonly IAdminBookingManagementService
        _adminBookingManagementService;

    // Purpose:
    // Creates the controller and stores the dependencies required to serve its booking records, confirmation, rejection, rescheduling, and mechanic assignment actions.
    //
    // Used by:
    // ASP.NET Core dependency injection when the MVC controller is instantiated.
    //
    // Inputs:
    // - adminBookingManagementService (IAdminBookingManagementService): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    public AdminBookingsController(
        IAdminBookingManagementService adminBookingManagementService
    )
    {
        _adminBookingManagementService =
            adminBookingManagementService;
    }

    // Purpose:
    // Displays the main booking records, confirmation, rejection, rescheduling, and mechanic assignment page, applying any available filters and pagination before rendering the view.
    //
    // Called by:
    // The GET MVC action for `/AdminBookings/Index` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - status (BookingStatus?): An optional filter or state value used to narrow or control the operation.
    // - pageNumber (int): The one-based page number requested for paginated results.
    //
    // Process:
    // 1. Delegates business rules and persistence to the appropriate application service.
    // 2. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpGet]
    public async Task<IActionResult> Index(
        BookingStatus? status,
        int pageNumber = 1
    )
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var page = await _adminBookingManagementService
            .GetBookingsAsync(
                status,
                pageNumber,
                pageSize: 10,
                HttpContext.RequestAborted
            );

        // Render the MVC view with the prepared model and any validation messages.
        return View(new AdminBookingsListViewModel
        {
            Bookings = page.Items,
            SelectedStatus = status,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        });
    }

    // Purpose:
    // Loads and displays the detailed record required by the booking records, confirmation, rejection, rescheduling, and mechanic assignment workflow.
    //
    // Called by:
    // The GET MVC action for `/AdminBookings/Details` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Delegates business rules and persistence to the appropriate application service.
    // 2. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    [HttpGet]
    public async Task<IActionResult> Details(Guid bookingId)
    {
        var booking = await GetBookingOrNullAsync(bookingId);

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        var eligibleMechanicsResult =
            await _adminBookingManagementService
                .GetEligibleMechanicsAsync(
                    bookingId,
                    HttpContext.RequestAborted
                );

        // Render the MVC view with the prepared model and any validation messages.
        return View(new AdminBookingDetailsViewModel
        {
            Booking = booking,
            EligibleMechanics = eligibleMechanicsResult.Succeeded
                ? eligibleMechanicsResult.Mechanics
                : Array.Empty<MechanicResponse>(),

            EligibleMechanicsMessage =
                GetEligibleMechanicsMessage(
                    eligibleMechanicsResult.Failure
                )
        });
    }

    // Purpose:
    // Displays the confirm page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminBookings/Confirm` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    // 2. Stores a one-time success or error message for display after navigation.
    // 3. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    [HttpGet]
    public async Task<IActionResult> Confirm(Guid bookingId)
    {
        var booking = await GetBookingOrNullAsync(bookingId);

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (booking.Status != BookingStatus.Pending)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "Only pending bookings can be confirmed.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { bookingId }
            );
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(BuildConfirmModel(booking));
    }

    // Purpose:
    // Processes the submitted confirm form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminBookings/Confirm` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (ConfirmAdminBookingViewModel): The submitted or prepared model containing the values required by the operation.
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
    // - Concurrent updates are reported so the user can refresh instead of overwriting newer data.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(
        ConfirmAdminBookingViewModel input
    )
    {
        var booking = await GetBookingOrNullAsync(input.BookingId);

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var adminUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(adminUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        PopulateConfirmModel(input, booking);

        if (booking.Status != BookingStatus.Pending)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "Only pending bookings can be confirmed.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { bookingId = input.BookingId }
            );
        }

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        try
        {
            var result = await _adminBookingManagementService
                .ConfirmAsync(
                    input.BookingId,
                    adminUserId,
                    new ConfirmBookingRequest
                    {
                        ScheduledAppointmentAt =
                            AutoCareTime.FromAutoCareLocalDateTime(
                                input.ScheduledAppointmentAt!.Value
                            ),
                        AdminNotes = input.AdminNotes
                    },
                    HttpContext.RequestAborted
                );

            if (!result.Succeeded)
            {
                AddOperationFailureError(result.Failure);
                return View(input);
            }

            TempData["SuccessMessage"] =
                "Booking confirmed successfully.";

            return RedirectToAction(
                nameof(Details),
                new { bookingId = input.BookingId }
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The booking changed while confirmation was being processed. Refresh and try again."
            );

            return View(input);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The booking could not be confirmed. Refresh and try again."
            );

            return View(input);
        }
    }

    // Purpose:
    // Processes the submitted apply pending reschedule form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminBookings/ApplyPendingReschedule` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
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
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Requests without a usable authenticated user identity are challenged.
    // - Concurrent updates are reported so the user can refresh instead of overwriting newer data.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyPendingReschedule(
        Guid bookingId
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var adminUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(adminUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _adminBookingManagementService
                .ApproveLatestRescheduleAsync(
                    bookingId,
                    adminUserId,
                    HttpContext.RequestAborted
                );

            if (!result.Succeeded)
            {
                // Store a one-time user-facing message explaining why the requested workflow could not continue.
                TempData["ErrorMessage"] = result.Failure switch
                {
                    AdminBookingFailure.NoPendingRescheduleRequest =>
                        "There is no pending reschedule request for this booking.",

                    AdminBookingFailure.BookingCannotApplyReschedule =>
                        "Only confirmed bookings can apply a pending reschedule request.",

                    AdminBookingFailure.InvalidAppointmentTime =>
                        "The requested reschedule time has expired. Ask the customer to submit a new request.",

                    AdminBookingFailure.BookingNotFound =>
                        "Booking not found.",

                    _ => "The pending reschedule request could not be applied."
                };

                // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
                return RedirectToAction(
                    nameof(Details),
                    new { bookingId }
                );
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] =
                "The latest pending reschedule request was approved and applied.";

            return RedirectToAction(
                nameof(Details),
                new { bookingId }
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] =
                "The booking changed while the reschedule was being applied. Refresh and try again.";

            return RedirectToAction(
                nameof(Details),
                new { bookingId }
            );
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] =
                "The pending reschedule request could not be applied. Refresh and try again.";

            return RedirectToAction(
                nameof(Details),
                new { bookingId }
            );
        }
    }

    // Purpose:
    // Displays the reject page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminBookings/Reject` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    // 2. Stores a one-time success or error message for display after navigation.
    // 3. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    [HttpGet]
    public async Task<IActionResult> Reject(Guid bookingId)
    {
        var booking = await GetBookingOrNullAsync(bookingId);

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (booking.Status != BookingStatus.Pending)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "Only pending bookings can be rejected.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { bookingId }
            );
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(BuildRejectModel(booking));
    }

    // Purpose:
    // Processes the submitted reject form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminBookings/Reject` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (RejectAdminBookingViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Validates the submitted view model and redisplays the form when validation fails.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Maps domain records into view models or response structures intended for the user interface.
    // 4. Stores a one-time success or error message for display after navigation.
    // 5. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Concurrent updates are reported so the user can refresh instead of overwriting newer data.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(
        RejectAdminBookingViewModel input
    )
    {
        var booking = await GetBookingOrNullAsync(input.BookingId);

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        PopulateRejectModel(input, booking);

        if (booking.Status != BookingStatus.Pending)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "Only pending bookings can be rejected.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { bookingId = input.BookingId }
            );
        }

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _adminBookingManagementService
                .RejectAsync(
                    input.BookingId,
                    new RejectBookingRequest
                    {
                        RejectionReason = input.RejectionReason,
                        AdminNotes = input.AdminNotes
                    },
                    HttpContext.RequestAborted
                );

            if (!result.Succeeded)
            {
                AddOperationFailureError(result.Failure);
                return View(input);
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] =
                "Booking rejected successfully.";

            return RedirectToAction(
                nameof(Details),
                new { bookingId = input.BookingId }
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The booking changed while rejection was being processed. Refresh and try again."
            );

            return View(input);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The booking could not be rejected. Refresh and try again."
            );

            return View(input);
        }
    }

    // Purpose:
    // Displays the assign page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminBookings/Assign` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Delegates business rules and persistence to the appropriate application service.
    // 2. Maps domain records into view models or response structures intended for the user interface.
    // 3. Stores a one-time success or error message for display after navigation.
    // 4. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    [HttpGet]
    public async Task<IActionResult> Assign(Guid bookingId)
    {
        var booking = await GetBookingOrNullAsync(bookingId);

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (booking.Status is not BookingStatus.Confirmed
            and not BookingStatus.Assigned)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "Confirm and schedule the booking before assigning a mechanic.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { bookingId }
            );
        }

        var mechanicsResult =
            await _adminBookingManagementService
                .GetEligibleMechanicsAsync(
                    bookingId,
                    HttpContext.RequestAborted
                );

        if (!mechanicsResult.Succeeded)
        {
            TempData["ErrorMessage"] =
                GetEligibleMechanicsMessage(
                    mechanicsResult.Failure
                ) ?? "Eligible mechanics could not be loaded.";

            return RedirectToAction(
                nameof(Details),
                new { bookingId }
            );
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(BuildAssignModel(
            booking,
            mechanicsResult.Mechanics
        ));
    }

    // Purpose:
    // Processes the submitted assign form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminBookings/Assign` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (AssignMechanicViewModel): The submitted or prepared model containing the values required by the operation.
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
    // - Concurrent updates are reported so the user can refresh instead of overwriting newer data.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(
        AssignMechanicViewModel input
    )
    {
        var booking = await GetBookingOrNullAsync(input.BookingId);

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        var mechanicsResult =
            await _adminBookingManagementService
                .GetEligibleMechanicsAsync(
                    input.BookingId,
                    HttpContext.RequestAborted
                );

        if (!mechanicsResult.Succeeded)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                GetEligibleMechanicsMessage(
                    mechanicsResult.Failure
                ) ?? "Eligible mechanics could not be loaded.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { bookingId = input.BookingId }
            );
        }

        PopulateAssignModel(
            input,
            booking,
            mechanicsResult.Mechanics
        );

        if (booking.Status is not BookingStatus.Confirmed
            and not BookingStatus.Assigned)
        {
            TempData["ErrorMessage"] =
                "This booking can no longer be assigned.";

            return RedirectToAction(
                nameof(Details),
                new { bookingId = input.BookingId }
            );
        }

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var adminUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(adminUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        try
        {
            var result = await _adminBookingManagementService
                .AssignMechanicAsync(
                    input.BookingId,
                    adminUserId,
                    new AssignMechanicRequest
                    {
                        MechanicUserId = input.MechanicUserId,
                        AssignmentNotes = input.AssignmentNotes
                    },
                    HttpContext.RequestAborted
                );

            if (!result.Succeeded)
            {
                AddOperationFailureError(result.Failure);
                return View(input);
            }

            TempData["SuccessMessage"] =
                "Mechanic assigned successfully.";

            return RedirectToAction(
                nameof(Details),
                new { bookingId = input.BookingId }
            );
        }
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            ModelState.AddModelError(
                string.Empty,
                "The booking or mechanic schedule changed while assignment was being processed. Refresh and try again."
            );

            return View(input);
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The booking assignment changed while this request was being processed. Refresh and try again."
            );

            return View(input);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The booking assignment could not be saved. Refresh and try again."
            );

            return View(input);
        }
    }

    // Purpose:
    // Loads the booking or null data needed by the surrounding booking records, confirmation, rejection, rescheduling, and mechanic assignment workflow.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task<ServiceBooking?> GetBookingOrNullAsync(
        Guid bookingId
    )
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        return await _adminBookingManagementService.GetBookingAsync(
            bookingId,
            HttpContext.RequestAborted
        );
    }

    // Purpose:
    // Translates a service-layer failure into user-facing ModelState errors while keeping controller error handling consistent.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - failure (AdminBookingFailure): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    private void AddOperationFailureError(
        AdminBookingFailure failure
    )
    {
        switch (failure)
        {
            case AdminBookingFailure.InvalidAppointmentTime:
                ModelState.AddModelError(
                    nameof(ConfirmAdminBookingViewModel.ScheduledAppointmentAt),
                    "The scheduled appointment must be in the future."
                );
                break;

            case AdminBookingFailure.BookingCannotBeConfirmed:
                ModelState.AddModelError(
                    string.Empty,
                    "Only pending bookings can be confirmed."
                );
                break;

            case AdminBookingFailure.RejectionReasonRequired:
                ModelState.AddModelError(
                    nameof(RejectAdminBookingViewModel.RejectionReason),
                    "Provide a rejection reason with at least 5 characters."
                );
                break;

            case AdminBookingFailure.BookingCannotBeRejected:
                ModelState.AddModelError(
                    string.Empty,
                    "Only pending bookings can be rejected."
                );
                break;

            case AdminBookingFailure.BookingCannotBeAssigned:
                ModelState.AddModelError(
                    string.Empty,
                    "Only confirmed or assigned bookings can be assigned."
                );
                break;

            case AdminBookingFailure.BookingNotScheduled:
                ModelState.AddModelError(
                    string.Empty,
                    "Confirm and schedule the booking before assigning a mechanic."
                );
                break;

            case AdminBookingFailure.BookingServiceCentreRequired:
                ModelState.AddModelError(
                    string.Empty,
                    "The booking does not have a selected service centre."
                );
                break;

            case AdminBookingFailure.MechanicNotFound:
                ModelState.AddModelError(
                    nameof(AssignMechanicViewModel.MechanicUserId),
                    "Select an active mechanic from the list."
                );
                break;

            case AdminBookingFailure.MechanicNotAssignedToServiceCentre:
                ModelState.AddModelError(
                    nameof(AssignMechanicViewModel.MechanicUserId),
                    "The selected mechanic is not assigned to this booking's service centre."
                );
                break;

            case AdminBookingFailure.MechanicScheduleConflict:
                ModelState.AddModelError(
                    nameof(AssignMechanicViewModel.MechanicUserId),
                    "The selected mechanic already has an overlapping assigned booking."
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
    // Maps an application failure value to a clear user-facing message for the current workflow.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - failure (AdminBookingFailure): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static string? GetEligibleMechanicsMessage(
        AdminBookingFailure failure
    )
    {
        return failure switch
        {
            AdminBookingFailure.BookingServiceCentreRequired =>
                "This booking does not have a selected service centre.",

            AdminBookingFailure.BookingNotFound =>
                "Booking not found.",

            _ => null
        };
    }

    // Purpose:
    // Builds a confirm model object from existing domain data so the caller can render or return a consistent result.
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
    private static ConfirmAdminBookingViewModel BuildConfirmModel(
        ServiceBooking booking
    )
    {
        var pendingRequest = GetLatestPendingRescheduleRequest(booking);

        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new ConfirmAdminBookingViewModel
        {
            BookingId = booking.BookingId,
            BookingReference = booking.BookingReference,
            CustomerFullName =
                booking.CustomerUser?.FullName ?? string.Empty,
            VehicleRegistrationNumber =
                booking.Vehicle?.RegistrationNumber ?? string.Empty,
            PendingRescheduleAppointmentAt =
                pendingRequest?.RequestedAppointmentAt,
            PendingRescheduleReason = pendingRequest?.CustomerReason,
            ScheduledAppointmentAt =
                (pendingRequest?.RequestedAppointmentAt ??
                 booking.ScheduledAppointmentAt ??
                 booking.RequestedAppointmentAt)
                    .ToAutoCareLocalDateTime(),
            AdminNotes = booking.AdminNotes
        };
    }

    // Purpose:
    // Populates the confirm model with related data and display values required by the form or page.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - input (ConfirmAdminBookingViewModel): The submitted or prepared model containing the values required by the operation.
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
    private static void PopulateConfirmModel(
        ConfirmAdminBookingViewModel input,
        ServiceBooking booking
    )
    {
        var pendingRequest = GetLatestPendingRescheduleRequest(booking);

        input.BookingReference = booking.BookingReference;
        input.CustomerFullName =
            booking.CustomerUser?.FullName ?? string.Empty;
        input.VehicleRegistrationNumber =
            booking.Vehicle?.RegistrationNumber ?? string.Empty;
        input.PendingRescheduleAppointmentAt =
            pendingRequest?.RequestedAppointmentAt;
        input.PendingRescheduleReason = pendingRequest?.CustomerReason;
    }

    private static BookingRescheduleRequest?
        GetLatestPendingRescheduleRequest(ServiceBooking booking)
    {
        return booking.RescheduleRequests
            .Where(request =>
                request.Status == BookingRescheduleRequestStatus.Pending
            )
            .OrderByDescending(request => request.UpdatedAt)
            .ThenByDescending(request => request.CreatedAt)
            .FirstOrDefault();
    }

    // Purpose:
    // Builds a reject model object from existing domain data so the caller can render or return a consistent result.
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
    private static RejectAdminBookingViewModel BuildRejectModel(
        ServiceBooking booking
    )
    {
        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new RejectAdminBookingViewModel
        {
            BookingId = booking.BookingId,
            BookingReference = booking.BookingReference,
            CustomerFullName =
                booking.CustomerUser?.FullName ?? string.Empty,
            VehicleRegistrationNumber =
                booking.Vehicle?.RegistrationNumber ?? string.Empty,
            AdminNotes = booking.AdminNotes
        };
    }

    // Purpose:
    // Populates the reject model with related data and display values required by the form or page.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - input (RejectAdminBookingViewModel): The submitted or prepared model containing the values required by the operation.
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
    private static void PopulateRejectModel(
        RejectAdminBookingViewModel input,
        ServiceBooking booking
    )
    {
        input.BookingReference = booking.BookingReference;
        input.CustomerFullName =
            booking.CustomerUser?.FullName ?? string.Empty;
        input.VehicleRegistrationNumber =
            booking.Vehicle?.RegistrationNumber ?? string.Empty;
    }

    // Purpose:
    // Builds a assign model object from existing domain data so the caller can render or return a consistent result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - booking (ServiceBooking): The value supplied by MVC model binding or by the calling helper.
    // - mechanics (IReadOnlyList<MechanicResponse>): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static AssignMechanicViewModel BuildAssignModel(
        ServiceBooking booking,
        IReadOnlyList<MechanicResponse> mechanics
    )
    {
        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new AssignMechanicViewModel
        {
            BookingId = booking.BookingId,
            BookingReference = booking.BookingReference,
            CustomerFullName =
                booking.CustomerUser?.FullName ?? string.Empty,
            VehicleRegistrationNumber =
                booking.Vehicle?.RegistrationNumber ?? string.Empty,
            ServiceCentreName = booking.ServiceCentre?.Name,
            MechanicUserId = booking.Assignment?.MechanicUserId ??
                string.Empty,
            AssignmentNotes = booking.Assignment?.AssignmentNotes,
            EligibleMechanics = mechanics
        };
    }

    // Purpose:
    // Populates the assign model with related data and display values required by the form or page.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - input (AssignMechanicViewModel): The submitted or prepared model containing the values required by the operation.
    // - booking (ServiceBooking): The value supplied by MVC model binding or by the calling helper.
    // - mechanics (IReadOnlyList<MechanicResponse>): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static void PopulateAssignModel(
        AssignMechanicViewModel input,
        ServiceBooking booking,
        IReadOnlyList<MechanicResponse> mechanics
    )
    {
        input.BookingReference = booking.BookingReference;
        input.CustomerFullName =
            booking.CustomerUser?.FullName ?? string.Empty;
        input.VehicleRegistrationNumber =
            booking.Vehicle?.RegistrationNumber ?? string.Empty;
        input.ServiceCentreName = booking.ServiceCentre?.Name;
        input.EligibleMechanics = mechanics;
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
