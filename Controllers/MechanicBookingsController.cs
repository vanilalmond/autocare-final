using AutoCare.Common.Constants;
using AutoCare.DTOs.RepairRecommendations;
using AutoCare.Models;
using AutoCare.Models.Enums;
using AutoCare.Services;
using AutoCare.ViewModels.Mechanic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AutoCare.Controllers;

// This MVC controller provides mechanic work-management pages. It coordinates assigned bookings, progress updates, completion, and repair recommendations.
// Access is intended for Mechanic users where authorization is declared. The controller keeps HTTP and view concerns here while delegating reusable business rules to services or carefully scoped Entity Framework queries.
// Actions return views, redirects, challenges, or not-found results without exposing internal database details.
[Authorize(Roles = AppRoles.Mechanic)]
public class MechanicBookingsController : Controller
{
    private readonly IMechanicWorkService _mechanicWorkService;
    private readonly IRepairRecommendationService _repairRecommendationService;

    // Purpose:
    // Creates the controller and stores the dependencies required to serve its assigned bookings, progress updates, completion, and repair recommendations actions.
    //
    // Used by:
    // ASP.NET Core dependency injection when the MVC controller is instantiated.
    //
    // Inputs:
    // - mechanicWorkService (IMechanicWorkService): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    // - repairRecommendationService (IRepairRecommendationService): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    public MechanicBookingsController(
        IMechanicWorkService mechanicWorkService,
        IRepairRecommendationService repairRecommendationService
    )
    {
        _mechanicWorkService = mechanicWorkService;
        _repairRecommendationService = repairRecommendationService;
    }

    // Purpose:
    // Displays the main assigned bookings, progress updates, completion, and repair recommendations page, applying any available filters and pagination before rendering the view.
    //
    // Called by:
    // The GET MVC action for `/MechanicBookings/Index` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Mechanic workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - status (BookingStatus?): An optional filter or state value used to narrow or control the operation.
    // - pageNumber (int): The one-based page number requested for paginated results.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> Index(
        BookingStatus? status,
        int pageNumber = 1
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var mechanicUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (mechanicUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var page = await _mechanicWorkService
            .GetMyAssignedBookingsAsync(
                mechanicUserId,
                status,
                pageNumber,
                pageSize: 10,
                HttpContext.RequestAborted
            );

        // Render the MVC view with the prepared model and any validation messages.
        return View(new MechanicAssignedBookingsViewModel
        {
            Bookings = page.Items,
            SelectedStatus = status,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        });
    }

    // Purpose:
    // Loads and displays the detailed record required by the assigned bookings, progress updates, completion, and repair recommendations workflow.
    //
    // Called by:
    // The GET MVC action for `/MechanicBookings/Details` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Mechanic workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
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
        var mechanicUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (mechanicUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        var booking = await GetAssignedBookingOrNullAsync(
            bookingId,
            mechanicUserId
        );

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        var recommendationsResult =
            await _repairRecommendationService
                .GetMechanicBookingRecommendationsAsync(
                    bookingId,
                    mechanicUserId,
                    HttpContext.RequestAborted
                );

        // Render the MVC view with the prepared model and any validation messages.
        return View(new MechanicBookingDetailsViewModel
        {
            Booking = booking,
            Recommendations = recommendationsResult.Succeeded &&
                              recommendationsResult.Data is not null
                ? recommendationsResult.Data
                : Array.Empty<AdditionalRepairRecommendation>()
        });
    }

    // Purpose:
    // Displays the start page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/MechanicBookings/Start` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Mechanic workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpGet]
    public async Task<IActionResult> Start(Guid bookingId)
    {
        return await RenderWorkActionAsync(
            bookingId,
            expectedStatus: BookingStatus.Assigned,
            actionTitle: "Start Service",
            actionDescription:
                "Confirm that work is starting and record the initial service note.",
            submitButtonText: "Start Service",
            isCompletionAction: false
        );
    }

    // Purpose:
    // Processes the submitted start form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/MechanicBookings/Start` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Mechanic workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (MechanicWorkNotesViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(
        MechanicWorkNotesViewModel input
    )
    {
        return await ExecuteWorkActionAsync(
            input,
            expectedStatus: BookingStatus.Assigned,
            actionTitle: "Start Service",
            actionDescription:
                "Confirm that work is starting and record the initial service note.",
            submitButtonText: "Start Service",
            isCompletionAction: false,
            operation: (bookingId, mechanicUserId, notes) =>
                _mechanicWorkService.StartAsync(
                    bookingId,
                    mechanicUserId,
                    notes,
                    HttpContext.RequestAborted
                ),
            successMessage: "Service work has started."
        );
    }

    // Purpose:
    // Displays the add progress page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/MechanicBookings/AddProgress` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Mechanic workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpGet]
    public async Task<IActionResult> AddProgress(Guid bookingId)
    {
        return await RenderWorkActionAsync(
            bookingId,
            expectedStatus: BookingStatus.InProgress,
            actionTitle: "Add Progress Update",
            actionDescription:
                "Record the latest service work completed or an important finding.",
            submitButtonText: "Save Progress Update",
            isCompletionAction: false
        );
    }

    // Purpose:
    // Processes the submitted add progress form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/MechanicBookings/AddProgress` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Mechanic workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (MechanicWorkNotesViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddProgress(
        MechanicWorkNotesViewModel input
    )
    {
        return await ExecuteWorkActionAsync(
            input,
            expectedStatus: BookingStatus.InProgress,
            actionTitle: "Add Progress Update",
            actionDescription:
                "Record the latest service work completed or an important finding.",
            submitButtonText: "Save Progress Update",
            isCompletionAction: false,
            operation: (bookingId, mechanicUserId, notes) =>
                _mechanicWorkService.AddProgressAsync(
                    bookingId,
                    mechanicUserId,
                    notes,
                    HttpContext.RequestAborted
                ),
            successMessage: "Progress update saved."
        );
    }

    // Purpose:
    // Displays the complete page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/MechanicBookings/Complete` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Mechanic workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpGet]
    public async Task<IActionResult> Complete(Guid bookingId)
    {
        return await RenderWorkActionAsync(
            bookingId,
            expectedStatus: BookingStatus.InProgress,
            actionTitle: "Complete Service",
            actionDescription:
                "Confirm that all work is complete. Approved repair-recommendation parts will be deducted from inventory.",
            submitButtonText: "Complete Service",
            isCompletionAction: true
        );
    }

    // Purpose:
    // Processes the submitted complete form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/MechanicBookings/Complete` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Mechanic workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (MechanicWorkNotesViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(
        MechanicWorkNotesViewModel input
    )
    {
        return await ExecuteWorkActionAsync(
            input,
            expectedStatus: BookingStatus.InProgress,
            actionTitle: "Complete Service",
            actionDescription:
                "Confirm that all work is complete. Approved repair-recommendation parts will be deducted from inventory.",
            submitButtonText: "Complete Service",
            isCompletionAction: true,
            operation: (bookingId, mechanicUserId, notes) =>
                _mechanicWorkService.CompleteAsync(
                    bookingId,
                    mechanicUserId,
                    notes,
                    HttpContext.RequestAborted
                ),
            successMessage: "Service completed successfully."
        );
    }

    // Purpose:
    // Displays the create recommendation page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/MechanicBookings/CreateRecommendation` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Mechanic workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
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
    public async Task<IActionResult> CreateRecommendation(Guid bookingId)
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var mechanicUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (mechanicUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        var booking = await GetAssignedBookingOrNullAsync(
            bookingId,
            mechanicUserId
        );

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (booking.Status != BookingStatus.InProgress)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "Repair recommendations can only be created while service work is in progress.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(nameof(Details), new { bookingId });
        }

        // Build the request or view model that forms the boundary between domain data and the user interface.
        var model = new CreateMechanicRepairRecommendationViewModel
        {
            BookingId = booking.BookingId,
            BookingReference = booking.BookingReference,
            VehicleRegistrationNumber =
                booking.Vehicle?.RegistrationNumber ?? string.Empty,
            Items =
            [
                new MechanicRepairRecommendationItemViewModel
                {
                    ItemType = AdditionalRepairItemType.Labour,
                    Quantity = 1m
                }
            ]
        };

        var optionsLoaded = await PopulateRecommendationOptionsAsync(
            model,
            mechanicUserId
        );

        if (!optionsLoaded)
        {
            TempData["ErrorMessage"] =
                "Repair recommendation options are unavailable for this booking.";

            return RedirectToAction(nameof(Details), new { bookingId });
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(model);
    }

    // Purpose:
    // Processes the submitted create recommendation form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/MechanicBookings/CreateRecommendation` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Mechanic workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (CreateMechanicRepairRecommendationViewModel): The submitted or prepared model containing the values required by the operation.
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
    public async Task<IActionResult> CreateRecommendation(
        CreateMechanicRepairRecommendationViewModel input
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var mechanicUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (mechanicUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        var booking = await GetAssignedBookingOrNullAsync(
            input.BookingId,
            mechanicUserId
        );

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        await PopulateRecommendationOptionsAsync(input, mechanicUserId);

        ModelState.Remove(
            nameof(CreateMechanicRepairRecommendationViewModel.BookingReference)
        );
        ModelState.Remove(
            nameof(CreateMechanicRepairRecommendationViewModel.VehicleRegistrationNumber)
        );
        ModelState.Remove(
            nameof(CreateMechanicRepairRecommendationViewModel.AvailableParts)
        );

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
            var result = await _repairRecommendationService
                .CreateForMechanicAsync(
                    input.BookingId,
                    mechanicUserId,
                    input.ToRequest(),
                    HttpContext.RequestAborted
                );

            if (!result.Succeeded)
            {
                AddRecommendationFailureError(result.Failure);
                await PopulateRecommendationOptionsAsync(input, mechanicUserId);
                return View(input);
            }

            TempData["SuccessMessage"] =
                "Repair recommendation was submitted to the customer for approval.";

            return RedirectToAction(
                nameof(Details),
                new { bookingId = input.BookingId }
            );
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The repair recommendation could not be saved. Please try again."
            );

            await PopulateRecommendationOptionsAsync(input, mechanicUserId);
            return View(input);
        }
    }

    // Purpose:
    // Prepares and renders the shared work action  workflow using the requested booking state and page labels.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    // - expectedStatus (BookingStatus): The value supplied by MVC model binding or by the calling helper.
    // - actionTitle (string): The value supplied by MVC model binding or by the calling helper.
    // - actionDescription (string): The value supplied by MVC model binding or by the calling helper.
    // - submitButtonText (string): The value supplied by MVC model binding or by the calling helper.
    // - isCompletionAction (bool): The value supplied by MVC model binding or by the calling helper.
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
    private async Task<IActionResult> RenderWorkActionAsync(
        Guid bookingId,
        BookingStatus expectedStatus,
        string actionTitle,
        string actionDescription,
        string submitButtonText,
        bool isCompletionAction
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var mechanicUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (mechanicUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        var booking = await GetAssignedBookingOrNullAsync(
            bookingId,
            mechanicUserId
        );

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (booking.Status != expectedStatus)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "This work action is no longer available for the booking's current status.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(nameof(Details), new { bookingId });
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(
            "WorkAction",
            BuildWorkActionModel(
                booking,
                actionTitle,
                actionDescription,
                submitButtonText,
                isCompletionAction
            )
        );
    }

    // Purpose:
    // Executes the shared work action  workflow, including validation, service invocation, and result handling.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - input (MechanicWorkNotesViewModel): The submitted or prepared model containing the values required by the operation.
    // - expectedStatus (BookingStatus): The value supplied by MVC model binding or by the calling helper.
    // - actionTitle (string): The value supplied by MVC model binding or by the calling helper.
    // - actionDescription (string): The value supplied by MVC model binding or by the calling helper.
    // - submitButtonText (string): The value supplied by MVC model binding or by the calling helper.
    // - isCompletionAction (bool): The value supplied by MVC model binding or by the calling helper.
    // - operation (Func<Guid, string, string, Task<MechanicWorkOperationResult>>): The value supplied by MVC model binding or by the calling helper.
    // - successMessage (string): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Validates the submitted view model and redisplays the form when validation fails.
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
    // - Invalid input is returned to the same form with user-facing validation messages.
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Requests without a usable authenticated user identity are challenged.
    // - Concurrent updates are reported so the user can refresh instead of overwriting newer data.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    private async Task<IActionResult> ExecuteWorkActionAsync(
        MechanicWorkNotesViewModel input,
        BookingStatus expectedStatus,
        string actionTitle,
        string actionDescription,
        string submitButtonText,
        bool isCompletionAction,
        Func<Guid, string, string, Task<MechanicWorkOperationResult>>
            operation,
        string successMessage
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var mechanicUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (mechanicUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        var booking = await GetAssignedBookingOrNullAsync(
            input.BookingId,
            mechanicUserId
        );

        if (booking is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        PopulateWorkActionModel(
            input,
            booking,
            actionTitle,
            actionDescription,
            submitButtonText,
            isCompletionAction
        );

        if (booking.Status != expectedStatus)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "This work action is no longer available for the booking's current status.";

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
            return View("WorkAction", input);
        }

        try
        {
            var result = await operation(
                input.BookingId,
                mechanicUserId,
                input.Notes
            );

            if (!result.Succeeded)
            {
                if (result.Failure ==
                    MechanicWorkFailure.AssignedBookingNotFound)
                {
                    return NotFound();
                }

                AddMechanicWorkFailureError(result.Failure);
                return View("WorkAction", input);
            }

            TempData["SuccessMessage"] = successMessage;

            return RedirectToAction(
                nameof(Details),
                new { bookingId = input.BookingId }
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The booking changed while this action was being saved. Refresh and try again."
            );

            return View("WorkAction", input);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The work action could not be saved. Refresh and try again."
            );

            return View("WorkAction", input);
        }
    }

    // Purpose:
    // Loads the assigned booking or null data needed by the surrounding assigned bookings, progress updates, completion, and repair recommendations workflow.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    // - mechanicUserId (string): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task<ServiceBooking?> GetAssignedBookingOrNullAsync(
        Guid bookingId,
        string mechanicUserId
    )
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        return await _mechanicWorkService.GetAssignedBookingAsync(
            bookingId,
            mechanicUserId,
            HttpContext.RequestAborted
        );
    }

    // Purpose:
    // Populates the recommendation options  with related data and display values required by the form or page.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - model (CreateMechanicRepairRecommendationViewModel): The submitted or prepared model containing the values required by the operation.
    // - mechanicUserId (string): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    private async Task<bool> PopulateRecommendationOptionsAsync(
        CreateMechanicRepairRecommendationViewModel model,
        string mechanicUserId
    )
    {
        var booking = await GetAssignedBookingOrNullAsync(
            model.BookingId,
            mechanicUserId
        );

        if (booking is null)
        {
            return false;
        }

        model.BookingReference = booking.BookingReference;
        model.VehicleRegistrationNumber =
            booking.Vehicle?.RegistrationNumber ?? string.Empty;

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var partsResult = await _repairRecommendationService
            .GetAvailablePartsForMechanicAsync(
                model.BookingId,
                mechanicUserId,
                HttpContext.RequestAborted
            );

        if (!partsResult.Succeeded || partsResult.Data is null)
        {
            ModelState.AddModelError(
                string.Empty,
                "Available service-centre parts could not be loaded."
            );

            model.AvailableParts =
                Array.Empty<AvailableServiceCentrePartResponse>();

            return false;
        }

        model.AvailableParts = partsResult.Data;
        return true;
    }

    // Purpose:
    // Translates a service-layer failure into user-facing ModelState errors while keeping controller error handling consistent.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - failure (MechanicWorkFailure): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    private void AddMechanicWorkFailureError(
        MechanicWorkFailure failure
    )
    {
        switch (failure)
        {
            case MechanicWorkFailure.InvalidWorkNotes:
                ModelState.AddModelError(
                    nameof(MechanicWorkNotesViewModel.Notes),
                    "Work notes must contain at least 3 characters."
                );
                break;

            case MechanicWorkFailure.BookingCannotBeStarted:
                ModelState.AddModelError(
                    string.Empty,
                    "Only assigned bookings can be started."
                );
                break;

            case MechanicWorkFailure.BookingNotInProgress:
                ModelState.AddModelError(
                    string.Empty,
                    "Progress updates can only be added while work is in progress."
                );
                break;

            case MechanicWorkFailure.BookingCannotBeCompleted:
                ModelState.AddModelError(
                    string.Empty,
                    "Only in-progress bookings can be completed."
                );
                break;

            case MechanicWorkFailure.PartReservationNotAvailable:
                ModelState.AddModelError(
                    string.Empty,
                    "An approved repair recommendation has a missing or unavailable part reservation."
                );
                break;

            case MechanicWorkFailure.InventoryUnavailable:
                ModelState.AddModelError(
                    string.Empty,
                    "Reserved parts could not be deducted because inventory is no longer available."
                );
                break;

            default:
                ModelState.AddModelError(
                    string.Empty,
                    "The work action could not be completed."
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
    // - failure (RepairRecommendationFailure): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    private void AddRecommendationFailureError(
        RepairRecommendationFailure failure
    )
    {
        switch (failure)
        {
            case RepairRecommendationFailure.BookingNotInProgress:
                ModelState.AddModelError(
                    string.Empty,
                    "Repair recommendations can only be created while service work is in progress."
                );
                break;

            case RepairRecommendationFailure.NoRecommendationItems:
                ModelState.AddModelError(
                    nameof(CreateMechanicRepairRecommendationViewModel.Items),
                    "Add at least one repair item."
                );
                break;

            case RepairRecommendationFailure.InvalidRepairItemType:
                ModelState.AddModelError(
                    string.Empty,
                    "One or more repair item types are invalid."
                );
                break;

            case RepairRecommendationFailure.PartRequired:
                ModelState.AddModelError(
                    string.Empty,
                    "Every Part item must select a catalogue part."
                );
                break;

            case RepairRecommendationFailure.PartQuantityMustBeWhole:
                ModelState.AddModelError(
                    string.Empty,
                    "Part quantity must be a whole number greater than zero."
                );
                break;

            case RepairRecommendationFailure.PartNotAllowedForItemType:
                ModelState.AddModelError(
                    string.Empty,
                    "Only Part items may select a catalogue part."
                );
                break;

            case RepairRecommendationFailure.PartUnavailableAtServiceCentre:
                ModelState.AddModelError(
                    string.Empty,
                    "One or more selected parts are unavailable at this booking's service centre."
                );
                break;

            case RepairRecommendationFailure.InvalidRecommendationTotal:
                ModelState.AddModelError(
                    string.Empty,
                    "The estimated total must be greater than zero."
                );
                break;

            default:
                ModelState.AddModelError(
                    string.Empty,
                    "The repair recommendation could not be created."
                );
                break;
        }
    }

    // Purpose:
    // Builds a work action model object from existing domain data so the caller can render or return a consistent result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - booking (ServiceBooking): The value supplied by MVC model binding or by the calling helper.
    // - actionTitle (string): The value supplied by MVC model binding or by the calling helper.
    // - actionDescription (string): The value supplied by MVC model binding or by the calling helper.
    // - submitButtonText (string): The value supplied by MVC model binding or by the calling helper.
    // - isCompletionAction (bool): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static MechanicWorkNotesViewModel BuildWorkActionModel(
        ServiceBooking booking,
        string actionTitle,
        string actionDescription,
        string submitButtonText,
        bool isCompletionAction
    )
    {
        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new MechanicWorkNotesViewModel
        {
            BookingId = booking.BookingId,
            BookingReference = booking.BookingReference,
            VehicleRegistrationNumber =
                booking.Vehicle?.RegistrationNumber ?? string.Empty,
            ActionTitle = actionTitle,
            ActionDescription = actionDescription,
            SubmitButtonText = submitButtonText,
            IsCompletionAction = isCompletionAction
        };
    }

    // Purpose:
    // Populates the work action model with related data and display values required by the form or page.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - model (MechanicWorkNotesViewModel): The submitted or prepared model containing the values required by the operation.
    // - booking (ServiceBooking): The value supplied by MVC model binding or by the calling helper.
    // - actionTitle (string): The value supplied by MVC model binding or by the calling helper.
    // - actionDescription (string): The value supplied by MVC model binding or by the calling helper.
    // - submitButtonText (string): The value supplied by MVC model binding or by the calling helper.
    // - isCompletionAction (bool): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static void PopulateWorkActionModel(
        MechanicWorkNotesViewModel model,
        ServiceBooking booking,
        string actionTitle,
        string actionDescription,
        string submitButtonText,
        bool isCompletionAction
    )
    {
        model.BookingReference = booking.BookingReference;
        model.VehicleRegistrationNumber =
            booking.Vehicle?.RegistrationNumber ?? string.Empty;
        model.ActionTitle = actionTitle;
        model.ActionDescription = actionDescription;
        model.SubmitButtonText = submitButtonText;
        model.IsCompletionAction = isCompletionAction;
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
