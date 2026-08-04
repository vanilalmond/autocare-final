using AutoCare.Common.Constants;
using AutoCare.DTOs.Inventory;
using AutoCare.DTOs.Parts;
using AutoCare.Models;
using AutoCare.Models.Enums;
using AutoCare.Services;
using AutoCare.ViewModels.AdminInventory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Claims;

namespace AutoCare.Controllers;

// This MVC controller provides administrator inventory-management pages. It coordinates parts, service-centre stock, stock movements, and inventory adjustments.
// Access is intended for Admin users where authorization is declared. The controller keeps HTTP and view concerns here while delegating reusable business rules to services or carefully scoped Entity Framework queries.
// Actions return views, redirects, challenges, or not-found results without exposing internal database details.
[Authorize(Roles = AppRoles.Admin)]
public class AdminInventoryController : Controller
{
    private readonly IAdminInventoryManagementService
        _inventoryManagementService;

    // Purpose:
    // Creates the controller and stores the dependencies required to serve its parts, service-centre stock, stock movements, and inventory adjustments actions.
    //
    // Used by:
    // ASP.NET Core dependency injection when the MVC controller is instantiated.
    //
    // Inputs:
    // - inventoryManagementService (IAdminInventoryManagementService): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    public AdminInventoryController(
        IAdminInventoryManagementService inventoryManagementService
    )
    {
        _inventoryManagementService = inventoryManagementService;
    }

    // Purpose:
    // Displays the main parts, service-centre stock, stock movements, and inventory adjustments page, applying any available filters and pagination before rendering the view.
    //
    // Called by:
    // The GET MVC action for `/AdminInventory/Index` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - search (string?): The value supplied by MVC model binding or by the calling helper.
    // - partIsActive (bool?): The value supplied by MVC model binding or by the calling helper.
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
        string? search,
        bool? partIsActive,
        int pageNumber = 1
    )
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var partsPage = await _inventoryManagementService.GetPartsAsync(
            search,
            partIsActive,
            pageNumber,
            pageSize: 10,
            HttpContext.RequestAborted
        );

        var serviceCentres = await _inventoryManagementService
            .GetActiveServiceCentresAsync(HttpContext.RequestAborted);

        // Render the MVC view with the prepared model and any validation messages.
        return View(new AdminInventoryOverviewViewModel
        {
            Parts = partsPage.Items,
            ServiceCentres = serviceCentres,
            Search = search,
            PartIsActive = partIsActive,
            PageNumber = partsPage.PageNumber,
            PageSize = partsPage.PageSize,
            TotalCount = partsPage.TotalCount
        });
    }

    // Purpose:
    // Displays the create part page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminInventory/CreatePart` under conventional controller routing.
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
    public IActionResult CreatePart()
    {
        // Render the MVC view with the prepared model and any validation messages.
        return View("PartForm", new PartFormViewModel());
    }

    // Purpose:
    // Processes the submitted create part form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminInventory/CreatePart` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (PartFormViewModel): The submitted or prepared model containing the values required by the operation.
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
    public async Task<IActionResult> CreatePart(PartFormViewModel input)
    {
        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View("PartForm", input);
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _inventoryManagementService.CreatePartAsync(
                new CreatePartRequest
                {
                    PartNumber = input.PartNumber,
                    Name = input.Name,
                    Category = input.Category,
                    UnitPrice = input.UnitPrice,
                    ReorderLevel = input.ReorderLevel
                },
                HttpContext.RequestAborted
            );

            if (!result.Succeeded)
            {
                AddInventoryFailureError(result.Failure);
                return View("PartForm", input);
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] =
                "Catalogue part created successfully.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(nameof(Index));
        }
        // Convert database constraint or save failures into a safe response without exposing internal details.
        catch (PostgresException exception)
            when (exception.SqlState == "23505")
        {
            ModelState.AddModelError(
                nameof(input.PartNumber),
                "A part with this part number already exists."
            );

            return View("PartForm", input);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The part could not be saved. Refresh and try again."
            );

            return View("PartForm", input);
        }
    }

    // Purpose:
    // Displays the edit part page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminInventory/EditPart` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - partId (Guid): The identifier used to locate and scope the relevant application record.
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
    public async Task<IActionResult> EditPart(Guid partId)
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var part = await _inventoryManagementService.GetPartAsync(
            partId,
            HttpContext.RequestAborted
        );

        if (part is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(
            "PartForm",
            new PartFormViewModel
            {
                PartId = part.PartId,
                PartNumber = part.PartNumber,
                Name = part.Name,
                Category = part.Category,
                UnitPrice = part.UnitPrice,
                ReorderLevel = part.ReorderLevel,
                IsActive = part.IsActive
            }
        );
    }

    // Purpose:
    // Processes the submitted edit part form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminInventory/EditPart` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (PartFormViewModel): The submitted or prepared model containing the values required by the operation.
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
    public async Task<IActionResult> EditPart(PartFormViewModel input)
    {
        if (!input.PartId.HasValue)
        {
            return BadRequest();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var part = await _inventoryManagementService.GetPartAsync(
            input.PartId.Value,
            HttpContext.RequestAborted
        );

        if (part is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        input.IsActive = part.IsActive;

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View("PartForm", input);
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            var result = await _inventoryManagementService.UpdatePartAsync(
                input.PartId.Value,
                new UpdatePartRequest
                {
                    PartNumber = input.PartNumber,
                    Name = input.Name,
                    Category = input.Category,
                    UnitPrice = input.UnitPrice,
                    ReorderLevel = input.ReorderLevel
                },
                HttpContext.RequestAborted
            );

            if (!result.Succeeded)
            {
                AddInventoryFailureError(result.Failure);
                return View("PartForm", input);
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] =
                "Catalogue part updated successfully.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(nameof(Index));
        }
        // Convert database constraint or save failures into a safe response without exposing internal details.
        catch (PostgresException exception)
            when (exception.SqlState == "23505")
        {
            ModelState.AddModelError(
                nameof(input.PartNumber),
                "A part with this part number already exists."
            );

            return View("PartForm", input);
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The part changed while this update was being saved. Refresh and try again."
            );

            return View("PartForm", input);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The part could not be updated. Refresh and try again."
            );

            return View("PartForm", input);
        }
    }

    // Purpose:
    // Processes the submitted change part status form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminInventory/ChangePartStatus` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - partId (Guid): The identifier used to locate and scope the relevant application record.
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
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePartStatus(
        Guid partId,
        bool isActive
    )
    {
        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _inventoryManagementService
                .UpdatePartStatusAsync(
                    partId,
                    new UpdatePartStatusRequest
                    {
                        IsActive = isActive
                    },
                    HttpContext.RequestAborted
                );

            if (!result.Succeeded)
            {
                // Store a one-time user-facing message explaining why the requested workflow could not continue.
                TempData["ErrorMessage"] =
                    GetInventoryFailureMessage(result.Failure);

                // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
                return RedirectToAction(nameof(Index));
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] = isActive
                ? "Part activated successfully."
                : "Part deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }
        // Convert database constraint or save failures into a safe response without exposing internal details.
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] =
                "The part status could not be saved. Refresh and try again.";

            return RedirectToAction(nameof(Index));
        }
    }

    // Purpose:
    // Supports the parts, service-centre stock, stock movements, and inventory adjustments workflow by performing the service centre inventory operation and returning a controller-appropriate result.
    //
    // Called by:
    // The GET MVC action for `/AdminInventory/ServiceCentreInventory` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - serviceCentreId (Guid): The identifier used to locate and scope the relevant application record.
    // - lowStockOnly (bool?): The value supplied by MVC model binding or by the calling helper.
    // - partIsActive (bool?): The value supplied by MVC model binding or by the calling helper.
    // - pageNumber (int): The one-based page number requested for paginated results.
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
    public async Task<IActionResult> ServiceCentreInventory(
        Guid serviceCentreId,
        bool? lowStockOnly,
        bool? partIsActive,
        int pageNumber = 1
    )
    {
        var model = await BuildServiceCentreInventoryViewModelAsync(
            serviceCentreId,
            lowStockOnly,
            partIsActive,
            pageNumber
        );

        if (model is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(model);
    }

    // Purpose:
    // Adds a part to service-centre inventory for the selected record while enforcing the authorization and business rules of the parts, service-centre stock, stock movements, and inventory adjustments workflow.
    //
    // Called by:
    // The GET MVC action for `/AdminInventory/AddInventoryItem` under conventional controller routing.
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
    public async Task<IActionResult> AddInventoryItem(Guid serviceCentreId)
    {
        var model = await BuildAddInventoryItemViewModelAsync(
            serviceCentreId
        );

        if (model is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(model);
    }

    // Purpose:
    // Processes the submitted add inventory item form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminInventory/AddInventoryItem` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (AddInventoryItemViewModel): The submitted or prepared model containing the values required by the operation.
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
    public async Task<IActionResult> AddInventoryItem(
        AddInventoryItemViewModel input
    )
    {
        var availableParts = await GetAvailablePartsAsync();
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var serviceCentres = await _inventoryManagementService
            .GetActiveServiceCentresAsync(HttpContext.RequestAborted);

        var serviceCentre = serviceCentres.FirstOrDefault(
            centre => centre.ServiceCentreId == input.ServiceCentreId
        );

        if (serviceCentre is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        input.ServiceCentreName = serviceCentre.Name;
        input.AvailableParts = availableParts;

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

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            var result = await _inventoryManagementService
                .AddInventoryItemAsync(
                    input.ServiceCentreId,
                    adminUserId,
                    new CreateServiceCentreInventoryRequest
                    {
                        PartId = input.PartId!.Value,
                        QuantityInStock = input.QuantityInStock
                    },
                    HttpContext.RequestAborted
                );

            if (!result.Succeeded)
            {
                AddInventoryFailureError(result.Failure);
                return View(input);
            }

            TempData["SuccessMessage"] =
                "Part was added to the service-centre inventory.";

            return RedirectToAction(
                nameof(ServiceCentreInventory),
                new { serviceCentreId = input.ServiceCentreId }
            );
        }
        catch (PostgresException exception)
            when (exception.SqlState == "23505")
        {
            ModelState.AddModelError(
                nameof(input.PartId),
                "This part is already present in the selected service-centre inventory."
            );

            return View(input);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The inventory item could not be saved. Refresh and try again."
            );

            return View(input);
        }
    }

    // Purpose:
    // Displays the stock in page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminInventory/StockIn` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - inventoryId (Guid): The identifier used to locate and scope the relevant application record.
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
    public async Task<IActionResult> StockIn(Guid inventoryId)
    {
        var inventory = await GetInventoryOrNullAsync(inventoryId);

        if (inventory is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(BuildStockInModel(inventory));
    }

    // Purpose:
    // Processes the submitted stock in form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminInventory/StockIn` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (InventoryStockInViewModel): The submitted or prepared model containing the values required by the operation.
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
    public async Task<IActionResult> StockIn(
        InventoryStockInViewModel input
    )
    {
        var inventory = await GetInventoryOrNullAsync(input.InventoryId);

        if (inventory is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        PopulateStockInModel(input, inventory);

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

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _inventoryManagementService.StockInAsync(
                input.InventoryId,
                adminUserId,
                new CreateInventoryStockInRequest
                {
                    Quantity = input.Quantity,
                    Notes = input.Notes
                },
                HttpContext.RequestAborted
            );

            if (!result.Succeeded)
            {
                AddInventoryFailureError(result.Failure);
                return View(input);
            }

            TempData["SuccessMessage"] =
                "Stock-in transaction recorded successfully.";

            return RedirectToAction(
                nameof(ServiceCentreInventory),
                new { serviceCentreId = input.ServiceCentreId }
            );
        }
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            ModelState.AddModelError(
                string.Empty,
                "Inventory changed while stock-in was being processed. Refresh and try again."
            );

            return View(input);
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Inventory changed while stock-in was being processed. Refresh and try again."
            );

            return View(input);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The stock-in transaction could not be saved. Refresh and try again."
            );

            return View(input);
        }
    }

    // Purpose:
    // Displays the adjust page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminInventory/Adjust` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - inventoryId (Guid): The identifier used to locate and scope the relevant application record.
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
    public async Task<IActionResult> Adjust(Guid inventoryId)
    {
        var inventory = await GetInventoryOrNullAsync(inventoryId);

        if (inventory is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(BuildAdjustmentModel(inventory));
    }

    // Purpose:
    // Processes the submitted adjust form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminInventory/Adjust` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (InventoryAdjustmentViewModel): The submitted or prepared model containing the values required by the operation.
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
    public async Task<IActionResult> Adjust(
        InventoryAdjustmentViewModel input
    )
    {
        var inventory = await GetInventoryOrNullAsync(input.InventoryId);

        if (inventory is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        PopulateAdjustmentModel(input, inventory);

        if (input.QuantityChange == 0)
        {
            ModelState.AddModelError(
                nameof(input.QuantityChange),
                "Quantity change cannot be zero."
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

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _inventoryManagementService.AdjustAsync(
                input.InventoryId,
                adminUserId,
                new CreateInventoryAdjustmentRequest
                {
                    QuantityChange = input.QuantityChange,
                    Notes = input.Notes
                },
                HttpContext.RequestAborted
            );

            if (!result.Succeeded)
            {
                AddInventoryFailureError(result.Failure);
                return View(input);
            }

            TempData["SuccessMessage"] =
                "Inventory adjustment recorded successfully.";

            return RedirectToAction(
                nameof(ServiceCentreInventory),
                new { serviceCentreId = input.ServiceCentreId }
            );
        }
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            ModelState.AddModelError(
                string.Empty,
                "Inventory changed while this adjustment was being processed. Refresh and try again."
            );

            return View(input);
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Inventory changed while this adjustment was being processed. Refresh and try again."
            );

            return View(input);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The inventory adjustment could not be saved. Refresh and try again."
            );

            return View(input);
        }
    }

    // Purpose:
    // Supports the parts, service-centre stock, stock movements, and inventory adjustments workflow by performing the transactions operation and returning a controller-appropriate result.
    //
    // Called by:
    // The GET MVC action for `/AdminInventory/Transactions` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - inventoryId (Guid): The identifier used to locate and scope the relevant application record.
    // - transactionType (InventoryTransactionType?): An optional filter or state value used to narrow or control the operation.
    // - pageNumber (int): The one-based page number requested for paginated results.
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
    public async Task<IActionResult> Transactions(
        Guid inventoryId,
        InventoryTransactionType? transactionType,
        int pageNumber = 1
    )
    {
        var inventory = await GetInventoryOrNullAsync(inventoryId);

        if (inventory is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var pageResult = await _inventoryManagementService
            .GetTransactionsAsync(
                inventoryId,
                transactionType,
                from: null,
                to: null,
                pageNumber,
                pageSize: 20,
                HttpContext.RequestAborted
            );

        if (!pageResult.Succeeded)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                GetInventoryFailureMessage(pageResult.Failure);

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(ServiceCentreInventory),
                new { serviceCentreId = inventory.ServiceCentreId }
            );
        }

        var page = pageResult.Data!;

        // Render the MVC view with the prepared model and any validation messages.
        return View(new InventoryTransactionsViewModel
        {
            Inventory = inventory,
            Transactions = page.Items,
            SelectedTransactionType = transactionType,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        });
    }

    private async Task<ServiceCentreInventoryViewModel?>
        BuildServiceCentreInventoryViewModelAsync(
            Guid serviceCentreId,
            bool? lowStockOnly,
            bool? partIsActive,
            int pageNumber
        )
    {
        var serviceCentres = await _inventoryManagementService
            .GetActiveServiceCentresAsync(HttpContext.RequestAborted);

        var serviceCentre = serviceCentres.FirstOrDefault(
            centre => centre.ServiceCentreId == serviceCentreId
        );

        if (serviceCentre is null)
        {
            return null;
        }

        var pageResult = await _inventoryManagementService
            .GetServiceCentreInventoryAsync(
                serviceCentreId,
                lowStockOnly,
                partIsActive,
                pageNumber,
                pageSize: 15,
                HttpContext.RequestAborted
            );

        if (!pageResult.Succeeded || pageResult.Data is null)
        {
            return null;
        }

        var page = pageResult.Data;

        return new ServiceCentreInventoryViewModel
        {
            ServiceCentre = serviceCentre,
            ServiceCentres = serviceCentres,
            InventoryItems = page.Items,
            LowStockOnly = lowStockOnly,
            PartIsActive = partIsActive,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        };
    }

    private async Task<AddInventoryItemViewModel?>
        BuildAddInventoryItemViewModelAsync(Guid serviceCentreId)
    {
        var serviceCentres = await _inventoryManagementService
            .GetActiveServiceCentresAsync(HttpContext.RequestAborted);

        var serviceCentre = serviceCentres.FirstOrDefault(
            centre => centre.ServiceCentreId == serviceCentreId
        );

        if (serviceCentre is null)
        {
            return null;
        }

        return new AddInventoryItemViewModel
        {
            ServiceCentreId = serviceCentreId,
            ServiceCentreName = serviceCentre.Name,
            AvailableParts = await GetAvailablePartsAsync()
        };
    }

    // Purpose:
    // Loads the available parts data needed by the surrounding parts, service-centre stock, stock movements, and inventory adjustments workflow.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Process:
    // 1. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task<IReadOnlyList<Part>> GetAvailablePartsAsync()
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var partsPage = await _inventoryManagementService.GetPartsAsync(
            search: null,
            isActive: true,
            pageNumber: 1,
            pageSize: 50,
            HttpContext.RequestAborted
        );

        return partsPage.Items;
    }

    // Purpose:
    // Loads the inventory or null data needed by the surrounding parts, service-centre stock, stock movements, and inventory adjustments workflow.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - inventoryId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task<ServiceCentreInventory?> GetInventoryOrNullAsync(
        Guid inventoryId
    )
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        return await _inventoryManagementService.GetInventoryItemAsync(
            inventoryId,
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
    // - failure (AdminInventoryFailure): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    private void AddInventoryFailureError(AdminInventoryFailure failure)
    {
        switch (failure)
        {
            case AdminInventoryFailure.InvalidPartDetails:
                ModelState.AddModelError(
                    string.Empty,
                    "Enter valid part details. Unit price and reorder level cannot be negative."
                );
                break;

            case AdminInventoryFailure.PartNumberAlreadyExists:
                ModelState.AddModelError(
                    nameof(PartFormViewModel.PartNumber),
                    "A part with this part number already exists."
                );
                break;

            case AdminInventoryFailure.PartNotFound:
                ModelState.AddModelError(
                    string.Empty,
                    "Part not found."
                );
                break;

            case AdminInventoryFailure.ServiceCentreNotFound:
                ModelState.AddModelError(
                    string.Empty,
                    "Service centre not found."
                );
                break;

            case AdminInventoryFailure.ServiceCentreInactive:
                ModelState.AddModelError(
                    string.Empty,
                    "Inventory cannot be changed for an inactive service centre."
                );
                break;

            case AdminInventoryFailure.PartInactive:
                ModelState.AddModelError(
                    string.Empty,
                    "Inventory cannot be changed for an inactive part."
                );
                break;

            case AdminInventoryFailure.PartRequired:
                ModelState.AddModelError(
                    nameof(AddInventoryItemViewModel.PartId),
                    "Select a catalogue part."
                );
                break;

            case AdminInventoryFailure.InventoryAlreadyExists:
                ModelState.AddModelError(
                    nameof(AddInventoryItemViewModel.PartId),
                    "This part already exists in the selected service-centre inventory."
                );
                break;

            case AdminInventoryFailure.InventoryNotFound:
                ModelState.AddModelError(
                    string.Empty,
                    "Inventory item not found."
                );
                break;

            case AdminInventoryFailure.InvalidStockInQuantity:
                ModelState.AddModelError(
                    nameof(InventoryStockInViewModel.Quantity),
                    "Stock-in quantity must be greater than zero."
                );
                break;

            case AdminInventoryFailure.InvalidAdjustment:
                ModelState.AddModelError(
                    nameof(InventoryAdjustmentViewModel.QuantityChange),
                    "Enter a non-zero quantity change that produces a valid stock quantity."
                );
                break;

            case AdminInventoryFailure.QuantityBelowReservedStock:
                ModelState.AddModelError(
                    nameof(InventoryAdjustmentViewModel.QuantityChange),
                    "The adjustment cannot reduce stock below the reserved quantity."
                );
                break;

            default:
                ModelState.AddModelError(
                    string.Empty,
                    "The inventory operation could not be completed."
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
    // - failure (AdminInventoryFailure): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static string GetInventoryFailureMessage(
        AdminInventoryFailure failure
    )
    {
        return failure switch
        {
            AdminInventoryFailure.ServiceCentreNotFound =>
                "Service centre not found.",

            AdminInventoryFailure.InventoryNotFound =>
                "Inventory item not found.",

            AdminInventoryFailure.InvalidTransactionDateRange =>
                "Transaction date range is invalid.",

            _ => "The requested inventory data could not be loaded."
        };
    }

    // Purpose:
    // Builds a stock in model object from existing domain data so the caller can render or return a consistent result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - inventory (ServiceCentreInventory): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static InventoryStockInViewModel BuildStockInModel(
        ServiceCentreInventory inventory
    )
    {
        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new InventoryStockInViewModel
        {
            InventoryId = inventory.ServiceCentreInventoryId,
            ServiceCentreId = inventory.ServiceCentreId,
            ServiceCentreName = inventory.ServiceCentre.Name,
            PartNumber = inventory.Part.PartNumber,
            PartName = inventory.Part.Name,
            QuantityInStock = inventory.QuantityInStock,
            ReservedQuantity = inventory.ReservedQuantity,
            AvailableQuantity = inventory.AvailableQuantity
        };
    }

    // Purpose:
    // Populates the stock in model with related data and display values required by the form or page.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - input (InventoryStockInViewModel): The submitted or prepared model containing the values required by the operation.
    // - inventory (ServiceCentreInventory): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static void PopulateStockInModel(
        InventoryStockInViewModel input,
        ServiceCentreInventory inventory
    )
    {
        input.ServiceCentreId = inventory.ServiceCentreId;
        input.ServiceCentreName = inventory.ServiceCentre.Name;
        input.PartNumber = inventory.Part.PartNumber;
        input.PartName = inventory.Part.Name;
        input.QuantityInStock = inventory.QuantityInStock;
        input.ReservedQuantity = inventory.ReservedQuantity;
        input.AvailableQuantity = inventory.AvailableQuantity;
    }

    // Purpose:
    // Builds a adjustment model object from existing domain data so the caller can render or return a consistent result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - inventory (ServiceCentreInventory): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static InventoryAdjustmentViewModel BuildAdjustmentModel(
        ServiceCentreInventory inventory
    )
    {
        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new InventoryAdjustmentViewModel
        {
            InventoryId = inventory.ServiceCentreInventoryId,
            ServiceCentreId = inventory.ServiceCentreId,
            ServiceCentreName = inventory.ServiceCentre.Name,
            PartNumber = inventory.Part.PartNumber,
            PartName = inventory.Part.Name,
            QuantityInStock = inventory.QuantityInStock,
            ReservedQuantity = inventory.ReservedQuantity,
            AvailableQuantity = inventory.AvailableQuantity
        };
    }

    // Purpose:
    // Populates the adjustment model with related data and display values required by the form or page.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - input (InventoryAdjustmentViewModel): The submitted or prepared model containing the values required by the operation.
    // - inventory (ServiceCentreInventory): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static void PopulateAdjustmentModel(
        InventoryAdjustmentViewModel input,
        ServiceCentreInventory inventory
    )
    {
        input.ServiceCentreId = inventory.ServiceCentreId;
        input.ServiceCentreName = inventory.ServiceCentre.Name;
        input.PartNumber = inventory.Part.PartNumber;
        input.PartName = inventory.Part.Name;
        input.QuantityInStock = inventory.QuantityInStock;
        input.ReservedQuantity = inventory.ReservedQuantity;
        input.AvailableQuantity = inventory.AvailableQuantity;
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
