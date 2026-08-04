using AutoCare.Common.Constants;
using AutoCare.Services;
using AutoCare.ViewModels.Vehicles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AutoCare.Controllers;

// This MVC controller provides customer vehicle-management pages. It coordinates vehicle registration, editing, ownership, and deactivation.
// Access is intended for Customer users where authorization is declared. The controller keeps HTTP and view concerns here while delegating reusable business rules to services or carefully scoped Entity Framework queries.
// Actions return views, redirects, challenges, or not-found results without exposing internal database details.
[Authorize(Roles = AppRoles.Customer)]
public class CustomerVehiclesController : Controller
{
    private readonly IVehicleService _vehicleService;

    // Purpose:
    // Creates the controller and stores the dependencies required to serve its vehicle registration, editing, ownership, and deactivation actions.
    //
    // Used by:
    // ASP.NET Core dependency injection when the MVC controller is instantiated.
    //
    // Inputs:
    // - vehicleService (IVehicleService): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    public CustomerVehiclesController(IVehicleService vehicleService)
    {
        _vehicleService = vehicleService;
    }

    // Purpose:
    // Displays the main vehicle registration, editing, ownership, and deactivation page, applying any available filters and pagination before rendering the view.
    //
    // Called by:
    // The GET MVC action for `/CustomerVehicles/Index` under conventional controller routing.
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
        var currentUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (currentUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var vehicles = await _vehicleService
            .GetActiveVehiclesAsync(currentUserId);

        // Render the MVC view with the prepared model and any validation messages.
        return View(vehicles);
    }

    // Purpose:
    // Displays the create page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/CustomerVehicles/Create` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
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
        return View(new VehicleFormViewModel());
    }

    // Purpose:
    // Processes the submitted create form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/CustomerVehicles/Create` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (VehicleFormViewModel): The submitted or prepared model containing the values required by the operation.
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
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    // - Requests without a usable authenticated user identity are challenged.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VehicleFormViewModel input)
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var currentUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (currentUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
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
            var result = await _vehicleService.CreateAsync(
                currentUserId,
                input.ToVehicleInput()
            );

            if (!result.Succeeded)
            {
                AddVehicleOperationError(result.Failure);
                return View(input);
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] =
                $"Vehicle {result.Vehicle!.RegistrationNumber} was added successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Vehicle could not be saved. Please try again."
            );

            return View(input);
        }
    }

    // Purpose:
    // Displays the edit page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/CustomerVehicles/Edit` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - vehicleId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Delegates business rules and persistence to the appropriate application service.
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
    public async Task<IActionResult> Edit(Guid vehicleId)
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var currentUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (currentUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var vehicle = await _vehicleService
            .GetOwnedActiveVehicleAsync(vehicleId, currentUserId);

        if (vehicle is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(VehicleFormViewModel.FromVehicle(vehicle));
    }

    // Purpose:
    // Processes the submitted edit form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/CustomerVehicles/Edit` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (VehicleFormViewModel): The submitted or prepared model containing the values required by the operation.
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
    public async Task<IActionResult> Edit(VehicleFormViewModel input)
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var currentUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (currentUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        if (!input.VehicleId.HasValue || input.VehicleId == Guid.Empty)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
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
            var result = await _vehicleService.UpdateAsync(
                input.VehicleId.Value,
                currentUserId,
                input.ToVehicleInput()
            );

            if (!result.Succeeded)
            {
                if (result.Failure == VehicleOperationFailure.VehicleNotFound)
                {
                    return NotFound();
                }

                AddVehicleOperationError(result.Failure);
                return View(input);
            }

            TempData["SuccessMessage"] =
                $"Vehicle {result.Vehicle!.RegistrationNumber} was updated successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Vehicle could not be updated. Please try again."
            );

            return View(input);
        }
    }

    // Purpose:
    // Displays the deactivate page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/CustomerVehicles/Deactivate` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - vehicleId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Delegates business rules and persistence to the appropriate application service.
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
    public async Task<IActionResult> Deactivate(Guid vehicleId)
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var currentUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (currentUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var vehicle = await _vehicleService
            .GetOwnedActiveVehicleAsync(vehicleId, currentUserId);

        if (vehicle is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(vehicle);
    }

    // Purpose:
    // Processes the submitted confirm deactivate form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/CustomerVehicles/ConfirmDeactivate` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - vehicleId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Stores a one-time success or error message for display after navigation.
    // 4. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Requests without a usable authenticated user identity are challenged.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmDeactivate(Guid vehicleId)
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var currentUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (currentUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _vehicleService.DeactivateAsync(
                vehicleId,
                currentUserId
            );

            if (!result.Succeeded)
            {
                // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
                return NotFound();
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] =
                $"Vehicle {result.Vehicle!.RegistrationNumber} was deactivated.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] =
                "Vehicle could not be deactivated. Please try again.";

            return RedirectToAction(nameof(Index));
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
    // Translates a service-layer failure into user-facing ModelState errors while keeping controller error handling consistent.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - failure (VehicleOperationFailure): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    private void AddVehicleOperationError(VehicleOperationFailure failure)
    {
        switch (failure)
        {
            case VehicleOperationFailure.DuplicateRegistrationNumber:
                ModelState.AddModelError(
                    nameof(VehicleFormViewModel.RegistrationNumber),
                    "A vehicle with this registration number already exists."
                );
                break;

            case VehicleOperationFailure.DuplicateVin:
                ModelState.AddModelError(
                    nameof(VehicleFormViewModel.Vin),
                    "A vehicle with this VIN already exists."
                );
                break;

            default:
                ModelState.AddModelError(
                    string.Empty,
                    "Vehicle operation could not be completed."
                );
                break;
        }
    }
}
