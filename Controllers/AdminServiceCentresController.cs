using AutoCare.Common.Constants;
using AutoCare.DTOs.ServiceCentres;
using AutoCare.Services;
using AutoCare.ViewModels.AdminServiceCentres;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Claims;

namespace AutoCare.Controllers;

// This MVC controller provides administrator service-centre pages. It coordinates service-centre details, operational status, and mechanic assignments.
// Access is intended for Admin users where authorization is declared. The controller keeps HTTP and view concerns here while delegating reusable business rules to services or carefully scoped Entity Framework queries.
// Actions return views, redirects, challenges, or not-found results without exposing internal database details.
[Authorize(Roles = AppRoles.Admin)]
public class AdminServiceCentresController : Controller
{
    private readonly IAdminServiceCentreManagementService
        _serviceCentreManagementService;

    // Purpose:
    // Creates the controller and stores the dependencies required to serve its service-centre details, operational status, and mechanic assignments actions.
    //
    // Used by:
    // ASP.NET Core dependency injection when the MVC controller is instantiated.
    //
    // Inputs:
    // - serviceCentreManagementService (IAdminServiceCentreManagementService): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    public AdminServiceCentresController(
        IAdminServiceCentreManagementService serviceCentreManagementService
    )
    {
        _serviceCentreManagementService = serviceCentreManagementService;
    }

    // Purpose:
    // Displays the main service-centre details, operational status, and mechanic assignments page, applying any available filters and pagination before rendering the view.
    //
    // Called by:
    // The GET MVC action for `/AdminServiceCentres/Index` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - isActive (bool?): An optional filter or state value used to narrow or control the operation.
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
        bool? isActive,
        int pageNumber = 1
    )
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var page = await _serviceCentreManagementService
            .GetServiceCentresAsync(
                isActive,
                pageNumber,
                pageSize: 12,
                HttpContext.RequestAborted
            );

        // Render the MVC view with the prepared model and any validation messages.
        return View(new AdminServiceCentresListViewModel
        {
            ServiceCentres = page.Items,
            IsActive = isActive,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        });
    }

    // Purpose:
    // Displays the create page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminServiceCentres/Create` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpGet]
    public IActionResult Create()
    {
        // Render the MVC view with the prepared model and any validation messages.
        return View("Form", new ServiceCentreFormViewModel());
    }

    // Purpose:
    // Processes the submitted create form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminServiceCentres/Create` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (ServiceCentreFormViewModel): The submitted or prepared model containing the values required by the operation.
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
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ServiceCentreFormViewModel input
    )
    {
        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View("Form", input);
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _serviceCentreManagementService
                .CreateServiceCentreAsync(
                    ToCreateRequest(input),
                    HttpContext.RequestAborted
                );

            if (!result.Succeeded)
            {
                AddFailureError(result.Failure);
                return View("Form", input);
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] =
                "Service centre created successfully.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { serviceCentreId = result.Data!.ServiceCentreId }
            );
        }
        // Convert database constraint or save failures into a safe response without exposing internal details.
        catch (PostgresException exception)
            when (exception.SqlState == "23505")
        {
            ModelState.AddModelError(
                nameof(input.Name),
                "A service centre with this name and city already exists."
            );

            return View("Form", input);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The service centre could not be saved. Refresh and try again."
            );

            return View("Form", input);
        }
    }

    // Purpose:
    // Loads and displays the detailed record required by the service-centre details, operational status, and mechanic assignments workflow.
    //
    // Called by:
    // The GET MVC action for `/AdminServiceCentres/Details` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - serviceCentreId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    [HttpGet]
    public async Task<IActionResult> Details(Guid serviceCentreId)
    {
        var model = await BuildDetailsViewModelAsync(serviceCentreId);

        if (model is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(model);
    }

    // Purpose:
    // Displays the edit page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminServiceCentres/Edit` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - serviceCentreId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    [HttpGet]
    public async Task<IActionResult> Edit(Guid serviceCentreId)
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var serviceCentre = await _serviceCentreManagementService
            .GetServiceCentreAsync(
                serviceCentreId,
                HttpContext.RequestAborted
            );

        if (serviceCentre is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View("Form", ToFormViewModel(serviceCentre));
    }

    // Purpose:
    // Processes the submitted edit form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminServiceCentres/Edit` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (ServiceCentreFormViewModel): The submitted or prepared model containing the values required by the operation.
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
    public async Task<IActionResult> Edit(
        ServiceCentreFormViewModel input
    )
    {
        if (!input.ServiceCentreId.HasValue)
        {
            return BadRequest();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var serviceCentre = await _serviceCentreManagementService
            .GetServiceCentreAsync(
                input.ServiceCentreId.Value,
                HttpContext.RequestAborted
            );

        if (serviceCentre is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        input.IsActive = serviceCentre.IsActive;

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View("Form", input);
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            var result = await _serviceCentreManagementService
                .UpdateServiceCentreAsync(
                    input.ServiceCentreId.Value,
                    ToUpdateRequest(input),
                    HttpContext.RequestAborted
                );

            if (!result.Succeeded)
            {
                AddFailureError(result.Failure);
                return View("Form", input);
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] =
                "Service centre details updated successfully.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { serviceCentreId = input.ServiceCentreId.Value }
            );
        }
        // Convert database constraint or save failures into a safe response without exposing internal details.
        catch (PostgresException exception)
            when (exception.SqlState == "23505")
        {
            ModelState.AddModelError(
                nameof(input.Name),
                "A service centre with this name and city already exists."
            );

            return View("Form", input);
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The service centre changed while this update was being processed. Refresh and try again."
            );

            return View("Form", input);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The service centre could not be updated. Refresh and try again."
            );

            return View("Form", input);
        }
    }

    // Purpose:
    // Processes the submitted change status form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminServiceCentres/ChangeStatus` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - serviceCentreId (Guid): The identifier used to locate and scope the relevant application record.
    // - isActive (bool): An optional filter or state value used to narrow or control the operation.
    //
    // Process:
    // 1. Delegates business rules and persistence to the appropriate application service.
    // 2. Maps domain records into view models or response structures intended for the user interface.
    // 3. Stores a one-time success or error message for display after navigation.
    // 4. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    //
    // Failure handling:
    // - Concurrent updates are reported so the user can refresh instead of overwriting newer data.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(
        Guid serviceCentreId,
        bool isActive
    )
    {
        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _serviceCentreManagementService
                .UpdateServiceCentreStatusAsync(
                    serviceCentreId,
                    new UpdateServiceCentreStatusRequest
                    {
                        IsActive = isActive
                    },
                    HttpContext.RequestAborted
                );

            if (!result.Succeeded)
            {
                // Store a one-time user-facing message explaining why the requested workflow could not continue.
                TempData["ErrorMessage"] =
                    GetFailureMessage(result.Failure);

                // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
                return RedirectToAction(
                    nameof(Details),
                    new { serviceCentreId }
                );
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] = isActive
                ? "Service centre activated successfully."
                : "Service centre deactivated successfully.";

            return RedirectToAction(
                nameof(Details),
                new { serviceCentreId }
            );
        }
        // Handle a stale write without overwriting changes saved by another request.
        catch (DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] =
                "The service centre changed while this action was being processed. Refresh and try again.";

            return RedirectToAction(
                nameof(Details),
                new { serviceCentreId }
            );
        }
        // Convert database constraint or save failures into a safe response without exposing internal details.
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] =
                "The service centre status could not be updated. Refresh and try again.";

            return RedirectToAction(
                nameof(Details),
                new { serviceCentreId }
            );
        }
    }

    // Purpose:
    // Processes the submitted assign mechanic form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminServiceCentres/AssignMechanic` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - serviceCentreId (Guid): The identifier used to locate and scope the relevant application record.
    // - mechanicUserId (string): The identifier used to locate and scope the relevant application record.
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
    public async Task<IActionResult> AssignMechanic(
        Guid serviceCentreId,
        string mechanicUserId
    )
    {
        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(mechanicUserId))
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] = "Select an available mechanic.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { serviceCentreId }
            );
        }

        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var currentAdminUserId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(currentAdminUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _serviceCentreManagementService
                .AssignMechanicAsync(
                    serviceCentreId,
                    mechanicUserId,
                    currentAdminUserId,
                    HttpContext.RequestAborted
                );

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] =
                    GetFailureMessage(result.Failure);

                return RedirectToAction(
                    nameof(Details),
                    new { serviceCentreId }
                );
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] =
                "Mechanic assigned to this service centre.";

            return RedirectToAction(
                nameof(Details),
                new { serviceCentreId }
            );
        }
        catch (PostgresException exception)
            when (exception.SqlState == "23505" ||
                  exception.SqlState == "40001")
        {
            TempData["ErrorMessage"] =
                "The mechanic assignment changed while this request was being processed. Refresh and try again.";

            return RedirectToAction(
                nameof(Details),
                new { serviceCentreId }
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] =
                "The mechanic assignment changed while this request was being processed. Refresh and try again.";

            return RedirectToAction(
                nameof(Details),
                new { serviceCentreId }
            );
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] =
                "The mechanic could not be assigned. Refresh and try again.";

            return RedirectToAction(
                nameof(Details),
                new { serviceCentreId }
            );
        }
    }

    // Purpose:
    // Processes the submitted remove mechanic form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminServiceCentres/RemoveMechanic` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - serviceCentreId (Guid): The identifier used to locate and scope the relevant application record.
    // - mechanicUserId (string): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Delegates business rules and persistence to the appropriate application service.
    // 2. Maps domain records into view models or response structures intended for the user interface.
    // 3. Stores a one-time success or error message for display after navigation.
    // 4. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    //
    // Failure handling:
    // - Concurrent updates are reported so the user can refresh instead of overwriting newer data.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveMechanic(
        Guid serviceCentreId,
        string mechanicUserId
    )
    {
        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _serviceCentreManagementService
                .RemoveMechanicAsync(
                    serviceCentreId,
                    mechanicUserId,
                    HttpContext.RequestAborted
                );

            if (!result.Succeeded)
            {
                // Store a one-time user-facing message explaining why the requested workflow could not continue.
                TempData["ErrorMessage"] =
                    GetFailureMessage(result.Failure);

                // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
                return RedirectToAction(
                    nameof(Details),
                    new { serviceCentreId }
                );
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] =
                "Mechanic removed from this service centre.";

            return RedirectToAction(
                nameof(Details),
                new { serviceCentreId }
            );
        }
        // Convert database constraint or save failures into a safe response without exposing internal details.
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            TempData["ErrorMessage"] =
                "The mechanic assignment changed while this request was being processed. Refresh and try again.";

            return RedirectToAction(
                nameof(Details),
                new { serviceCentreId }
            );
        }
        // Handle a stale write without overwriting changes saved by another request.
        catch (DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] =
                "The mechanic assignment changed while this request was being processed. Refresh and try again.";

            return RedirectToAction(
                nameof(Details),
                new { serviceCentreId }
            );
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] =
                "The mechanic assignment could not be removed. Refresh and try again.";

            return RedirectToAction(
                nameof(Details),
                new { serviceCentreId }
            );
        }
    }

    private async Task<ServiceCentreDetailsViewModel?>
        BuildDetailsViewModelAsync(Guid serviceCentreId)
    {
        var serviceCentre = await _serviceCentreManagementService
            .GetServiceCentreAsync(
                serviceCentreId,
                HttpContext.RequestAborted
            );

        if (serviceCentre is null)
        {
            return null;
        }

        var assignmentsResult = await _serviceCentreManagementService
            .GetMechanicAssignmentsAsync(
                serviceCentreId,
                HttpContext.RequestAborted
            );

        var availableMechanicsResult =
            await _serviceCentreManagementService
                .GetAvailableMechanicsAsync(
                    serviceCentreId,
                    HttpContext.RequestAborted
                );

        return new ServiceCentreDetailsViewModel
        {
            ServiceCentre = serviceCentre,
            MechanicAssignments = assignmentsResult.Data ??
                Array.Empty<AutoCare.Models.ServiceCentreMechanicAssignment>(),
            AvailableMechanics = availableMechanicsResult.Data ??
                Array.Empty<AutoCare.Models.ApplicationUser>()
        };
    }

    // Purpose:
    // Translates a service-layer failure into user-facing ModelState errors while keeping controller error handling consistent.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - failure (AdminServiceCentreManagementFailure): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    private void AddFailureError(
        AdminServiceCentreManagementFailure failure
    )
    {
        ModelState.AddModelError(
            string.Empty,
            GetFailureMessage(failure)
        );
    }

    // Purpose:
    // Maps an application failure value to a clear user-facing message for the current workflow.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - failure (AdminServiceCentreManagementFailure): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static string GetFailureMessage(
        AdminServiceCentreManagementFailure failure
    )
    {
        return failure switch
        {
            AdminServiceCentreManagementFailure.InvalidServiceCentreDetails =>
                "Enter all required service-centre details.",

            AdminServiceCentreManagementFailure.InvalidOperatingHours =>
                "Closing time must be later than opening time.",

            AdminServiceCentreManagementFailure.ServiceCentreNotFound =>
                "Service centre not found.",

            AdminServiceCentreManagementFailure.ServiceCentreAlreadyExists =>
                "A service centre with this name and city already exists.",

            AdminServiceCentreManagementFailure.ServiceCentreStatusRequired =>
                "Choose an active or inactive status.",

            AdminServiceCentreManagementFailure.ServiceCentreHasActiveBookings =>
                "This service centre cannot be deactivated because it has pending, confirmed, assigned, or in-progress bookings.",

            AdminServiceCentreManagementFailure.ServiceCentreInactive =>
                "Mechanics cannot be assigned to an inactive service centre.",

            AdminServiceCentreManagementFailure.MechanicNotFound =>
                "The selected active mechanic is no longer available.",

            AdminServiceCentreManagementFailure.MechanicAlreadyAssigned =>
                "This mechanic is already assigned to this service centre.",

            AdminServiceCentreManagementFailure.MechanicAssignmentNotFound =>
                "The mechanic is not assigned to this service centre.",

            AdminServiceCentreManagementFailure
                .MechanicHasActiveServiceCentreBookings =>
                "The mechanic cannot be removed while they have assigned or in-progress bookings at this service centre.",

            _ => "The requested operation could not be completed."
        };
    }

    // Purpose:
    // Maps internal application data into the create request required by the controller or view.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - input (ServiceCentreFormViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static CreateServiceCentreRequest ToCreateRequest(
        ServiceCentreFormViewModel input
    )
    {
        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new CreateServiceCentreRequest
        {
            Name = input.Name,
            AddressLine1 = input.AddressLine1,
            AddressLine2 = input.AddressLine2,
            City = input.City,
            State = input.State,
            PostalCode = input.PostalCode,
            Country = input.Country,
            ContactNumber = input.ContactNumber,
            Email = input.Email,
            OpeningTime = input.OpeningTime,
            ClosingTime = input.ClosingTime
        };
    }

    // Purpose:
    // Maps internal application data into the update request required by the controller or view.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - input (ServiceCentreFormViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static UpdateServiceCentreRequest ToUpdateRequest(
        ServiceCentreFormViewModel input
    )
    {
        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new UpdateServiceCentreRequest
        {
            Name = input.Name,
            AddressLine1 = input.AddressLine1,
            AddressLine2 = input.AddressLine2,
            City = input.City,
            State = input.State,
            PostalCode = input.PostalCode,
            Country = input.Country,
            ContactNumber = input.ContactNumber,
            Email = input.Email,
            OpeningTime = input.OpeningTime,
            ClosingTime = input.ClosingTime
        };
    }

    // Purpose:
    // Maps internal application data into the form view model required by the controller or view.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - serviceCentre (AutoCare.Models.ServiceCentre): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static ServiceCentreFormViewModel ToFormViewModel(
        AutoCare.Models.ServiceCentre serviceCentre
    )
    {
        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new ServiceCentreFormViewModel
        {
            ServiceCentreId = serviceCentre.ServiceCentreId,
            Name = serviceCentre.Name,
            AddressLine1 = serviceCentre.AddressLine1,
            AddressLine2 = serviceCentre.AddressLine2,
            City = serviceCentre.City,
            State = serviceCentre.State,
            PostalCode = serviceCentre.PostalCode,
            Country = serviceCentre.Country,
            ContactNumber = serviceCentre.ContactNumber,
            Email = serviceCentre.Email,
            OpeningTime = serviceCentre.OpeningTime,
            ClosingTime = serviceCentre.ClosingTime,
            IsActive = serviceCentre.IsActive
        };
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
