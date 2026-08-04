using AutoCare.Common.Constants;
using AutoCare.Data;
using AutoCare.Models;
using AutoCare.ViewModels.AdminServiceCatalogue;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Controllers;

// This MVC controller provides administrator service-catalogue pages. It coordinates service types, prices, duration, availability, and catalogue usage.
// Access is intended for Admin users where authorization is declared. The controller keeps HTTP and view concerns here while delegating reusable business rules to services or carefully scoped Entity Framework queries.
// Actions return views, redirects, challenges, or not-found results without exposing internal database details.
[Authorize(Roles = AppRoles.Admin)]
public class AdminServiceCatalogueController : Controller
{
    private readonly ApplicationDbContext _context;

    // Purpose:
    // Creates the controller and stores the dependencies required to serve its service types, prices, duration, availability, and catalogue usage actions.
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
    public AdminServiceCatalogueController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Purpose:
    // Displays the main service types, prices, duration, availability, and catalogue usage page, applying any available filters and pagination before rendering the view.
    //
    // Called by:
    // The GET MVC action for `/AdminServiceCatalogue/Index` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - isActive (bool?): An optional filter or state value used to narrow or control the operation.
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
    public async Task<IActionResult> Index(
        bool? isActive,
        int pageNumber = 1
    )
    {
        const int pageSize = 15;
        pageNumber = Math.Max(pageNumber, 1);

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var activeCount = await _context.ServiceTypes
            .AsNoTracking()
            .CountAsync(
                serviceType => serviceType.IsActive,
                HttpContext.RequestAborted
            );

        var inactiveCount = await _context.ServiceTypes
            .AsNoTracking()
            .CountAsync(
                serviceType => !serviceType.IsActive,
                HttpContext.RequestAborted
            );

        // Build a scoped Entity Framework query and load only the related data required by this workflow.
        var query = _context.ServiceTypes
            .AsNoTracking()
            .Select(serviceType =>
                new AdminServiceCatalogueListItemViewModel
                {
                    ServiceTypeId = serviceType.ServiceTypeId,
                    ServiceCode = serviceType.ServiceCode,
                    Name = serviceType.Name,
                    Description = serviceType.Description,
                    Category = serviceType.Category,
                    EstimatedDurationMinutes =
                        serviceType.EstimatedDurationMinutes,
                    BasePrice = serviceType.BasePrice,
                    IsActive = serviceType.IsActive,
                    BookingUsageCount =
                        serviceType.BookingServiceItems.Count,
                    CreatedAt = serviceType.CreatedAt,
                    UpdatedAt = serviceType.UpdatedAt
                }
            );

        if (isActive.HasValue)
        {
            query = query.Where(
                serviceType =>
                    serviceType.IsActive == isActive.Value
            );
        }

        var totalCount = await query.CountAsync(HttpContext.RequestAborted);
        var totalPages = totalCount == 0
            ? 1
            : (int)Math.Ceiling((double)totalCount / pageSize);

        pageNumber = Math.Min(pageNumber, totalPages);

        var serviceTypes = await query
            .OrderByDescending(serviceType => serviceType.IsActive)
            .ThenBy(serviceType => serviceType.Category)
            .ThenBy(serviceType => serviceType.Name)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(HttpContext.RequestAborted);

        // Render the MVC view with the prepared model and any validation messages.
        return View(new AdminServiceCatalogueListViewModel
        {
            ServiceTypes = serviceTypes,
            SelectedIsActive = isActive,
            ActiveCount = activeCount,
            InactiveCount = inactiveCount,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    // Purpose:
    // Displays the create page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminServiceCatalogue/Create` under conventional controller routing.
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
        return View(new AdminServiceTypeFormViewModel
        {
            IsActive = true
        });
    }

    // Purpose:
    // Processes the submitted create form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminServiceCatalogue/Create` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (AdminServiceTypeFormViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Validates the submitted view model and redisplays the form when validation fails.
    // 2. Builds or executes Entity Framework queries with the related data needed by the page.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Persists the validated state changes to the database.
    // 5. Maps domain records into view models or response structures intended for the user interface.
    // 6. Stores a one-time success or error message for display after navigation.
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
        AdminServiceTypeFormViewModel input
    )
    {
        NormalizeInput(input);

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        var hasDuplicate = await AddDuplicateErrorsAsync(
            input,
            excludedServiceTypeId: null
        );

        if (hasDuplicate)
        {
            return View(input);
        }

        var now = DateTimeOffset.UtcNow;

        var serviceType = new ServiceType
        {
            ServiceCode = input.ServiceCode,
            Name = input.Name,
            Description = NormalizeOptionalValue(input.Description),
            Category = input.Category,
            EstimatedDurationMinutes =
                input.EstimatedDurationMinutes,
            BasePrice = input.BasePrice,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        _context.ServiceTypes.Add(serviceType);

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            await _context.SaveChangesAsync(HttpContext.RequestAborted);
        }
        // Convert database constraint or save failures into a safe response without exposing internal details.
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The service type could not be saved. A service code or name may already exist."
            );

            return View(input);
        }

        // Store a one-time confirmation message that will be displayed after the redirect.
        TempData["SuccessMessage"] =
            "Service type created and made available for new bookings.";

        // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
        return RedirectToAction(
            nameof(Details),
            new { serviceTypeId = serviceType.ServiceTypeId }
        );
    }

    // Purpose:
    // Loads and displays the detailed record required by the service types, prices, duration, availability, and catalogue usage workflow.
    //
    // Called by:
    // The GET MVC action for `/AdminServiceCatalogue/Details` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - serviceTypeId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    [HttpGet]
    public async Task<IActionResult> Details(Guid serviceTypeId)
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var serviceType = await _context.ServiceTypes
            .AsNoTracking()
            .Include(existingServiceType =>
                existingServiceType.BookingServiceItems
            )
            .FirstOrDefaultAsync(existingServiceType =>
                existingServiceType.ServiceTypeId == serviceTypeId,
                HttpContext.RequestAborted
            );

        if (serviceType is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(new AdminServiceTypeDetailsViewModel
        {
            ServiceType = serviceType,
            BookingUsageCount =
                serviceType.BookingServiceItems.Count
        });
    }

    // Purpose:
    // Displays the edit page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminServiceCatalogue/Edit` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - serviceTypeId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    // 2. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    [HttpGet]
    public async Task<IActionResult> Edit(Guid serviceTypeId)
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var serviceType = await _context.ServiceTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(existingServiceType =>
                existingServiceType.ServiceTypeId == serviceTypeId,
                HttpContext.RequestAborted
            );

        if (serviceType is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        var bookingUsageCount = await GetBookingUsageCountAsync(
            serviceTypeId
        );

        // Render the MVC view with the prepared model and any validation messages.
        return View(ToFormViewModel(serviceType, bookingUsageCount));
    }

    // Purpose:
    // Processes the submitted edit form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminServiceCatalogue/Edit` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - serviceTypeId (Guid): The identifier used to locate and scope the relevant application record.
    // - input (AdminServiceTypeFormViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Validates the submitted view model and redisplays the form when validation fails.
    // 2. Builds or executes Entity Framework queries with the related data needed by the page.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Persists the validated state changes to the database.
    // 5. Maps domain records into view models or response structures intended for the user interface.
    // 6. Stores a one-time success or error message for display after navigation.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid serviceTypeId,
        AdminServiceTypeFormViewModel input
    )
    {
        if (serviceTypeId != input.ServiceTypeId)
        {
            return BadRequest();
        }

        NormalizeInput(input);

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var serviceType = await _context.ServiceTypes
            .FirstOrDefaultAsync(existingServiceType =>
                existingServiceType.ServiceTypeId == serviceTypeId,
                HttpContext.RequestAborted
            );

        if (serviceType is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        input.IsActive = serviceType.IsActive;
        input.BookingUsageCount = await GetBookingUsageCountAsync(
            serviceTypeId
        );

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        var hasDuplicate = await AddDuplicateErrorsAsync(
            input,
            serviceTypeId
        );

        if (hasDuplicate)
        {
            return View(input);
        }

        serviceType.ServiceCode = input.ServiceCode;
        serviceType.Name = input.Name;
        serviceType.Description = NormalizeOptionalValue(
            input.Description
        );
        serviceType.Category = input.Category;
        serviceType.EstimatedDurationMinutes =
            input.EstimatedDurationMinutes;
        serviceType.BasePrice = input.BasePrice;
        serviceType.UpdatedAt = DateTimeOffset.UtcNow;

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            await _context.SaveChangesAsync(HttpContext.RequestAborted);
        }
        // Convert database constraint or save failures into a safe response without exposing internal details.
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The service type could not be updated. A service code or name may already exist."
            );

            return View(input);
        }

        // Store a one-time confirmation message that will be displayed after the redirect.
        TempData["SuccessMessage"] =
            "Service type details updated successfully.";

        // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
        return RedirectToAction(
            nameof(Details),
            new { serviceTypeId }
        );
    }

    // Purpose:
    // Processes the submitted activate form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminServiceCatalogue/Activate` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - serviceTypeId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Persists the validated state changes to the database.
    // 4. Maps domain records into view models or response structures intended for the user interface.
    // 5. Stores a one-time success or error message for display after navigation.
    // 6. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(Guid serviceTypeId)
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var serviceType = await _context.ServiceTypes
            .FirstOrDefaultAsync(existingServiceType =>
                existingServiceType.ServiceTypeId == serviceTypeId,
                HttpContext.RequestAborted
            );

        if (serviceType is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (serviceType.IsActive)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "This service type is already active.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { serviceTypeId }
            );
        }

        serviceType.IsActive = true;
        serviceType.UpdatedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync(HttpContext.RequestAborted);

        // Store a one-time confirmation message that will be displayed after the redirect.
        TempData["SuccessMessage"] =
            "Service type activated. Customers can now select it for new bookings.";

        return RedirectToAction(
            nameof(Details),
            new { serviceTypeId }
        );
    }

    // Purpose:
    // Processes the submitted deactivate form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminServiceCatalogue/Deactivate` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - serviceTypeId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Persists the validated state changes to the database.
    // 4. Maps domain records into view models or response structures intended for the user interface.
    // 5. Stores a one-time success or error message for display after navigation.
    // 6. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(Guid serviceTypeId)
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var serviceType = await _context.ServiceTypes
            .FirstOrDefaultAsync(existingServiceType =>
                existingServiceType.ServiceTypeId == serviceTypeId,
                HttpContext.RequestAborted
            );

        if (serviceType is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (!serviceType.IsActive)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "This service type is already inactive.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { serviceTypeId }
            );
        }

        serviceType.IsActive = false;
        serviceType.UpdatedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync(HttpContext.RequestAborted);

        // Store a one-time confirmation message that will be displayed after the redirect.
        TempData["SuccessMessage"] =
            "Service type deactivated. Existing bookings retain their saved service details, but customers can no longer select it for new bookings.";

        return RedirectToAction(
            nameof(Details),
            new { serviceTypeId }
        );
    }

    // Purpose:
    // Translates a service-layer failure into user-facing ModelState errors while keeping controller error handling consistent.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - input (AdminServiceTypeFormViewModel): The submitted or prepared model containing the values required by the operation.
    // - excludedServiceTypeId (Guid?): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    // 2. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    private async Task<bool> AddDuplicateErrorsAsync(
        AdminServiceTypeFormViewModel input,
        Guid? excludedServiceTypeId
    )
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var codeExists = await _context.ServiceTypes
            .AsNoTracking()
            .AnyAsync(serviceType =>
                serviceType.ServiceCode == input.ServiceCode &&
                (!excludedServiceTypeId.HasValue ||
                 serviceType.ServiceTypeId !=
                    excludedServiceTypeId.Value),
                HttpContext.RequestAborted
            );

        var nameExists = await _context.ServiceTypes
            .AsNoTracking()
            .AnyAsync(serviceType =>
                serviceType.Name.ToLower() ==
                    input.Name.ToLower() &&
                (!excludedServiceTypeId.HasValue ||
                 serviceType.ServiceTypeId !=
                    excludedServiceTypeId.Value),
                HttpContext.RequestAborted
            );

        if (codeExists)
        {
            ModelState.AddModelError(
                nameof(input.ServiceCode),
                "A service type with this service code already exists."
            );
        }

        if (nameExists)
        {
            ModelState.AddModelError(
                nameof(input.Name),
                "A service type with this name already exists."
            );
        }

        return codeExists || nameExists;
    }

    // Purpose:
    // Loads the booking usage count data needed by the surrounding service types, prices, duration, availability, and catalogue usage workflow.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - serviceTypeId (Guid): The identifier used to locate and scope the relevant application record.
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
    private async Task<int> GetBookingUsageCountAsync(
        Guid serviceTypeId
    )
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        return await _context.BookingServiceItems
            .AsNoTracking()
            .CountAsync(item =>
                item.ServiceTypeId == serviceTypeId,
                HttpContext.RequestAborted
            );
    }

    // Purpose:
    // Maps internal application data into the form view model required by the controller or view.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - serviceType (ServiceType): The value supplied by MVC model binding or by the calling helper.
    // - bookingUsageCount (int): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static AdminServiceTypeFormViewModel ToFormViewModel(
        ServiceType serviceType,
        int bookingUsageCount
    )
    {
        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new AdminServiceTypeFormViewModel
        {
            ServiceTypeId = serviceType.ServiceTypeId,
            ServiceCode = serviceType.ServiceCode,
            Name = serviceType.Name,
            Description = serviceType.Description,
            Category = serviceType.Category,
            EstimatedDurationMinutes =
                serviceType.EstimatedDurationMinutes,
            BasePrice = serviceType.BasePrice,
            IsActive = serviceType.IsActive,
            BookingUsageCount = bookingUsageCount
        };
    }

    // Purpose:
    // Normalizes optional user-entered text so blank values and surrounding whitespace are handled consistently before validation or persistence.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - input (AdminServiceTypeFormViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static void NormalizeInput(
        AdminServiceTypeFormViewModel input
    )
    {
        input.ServiceCode = input.ServiceCode
            ?.Trim()
            .ToUpperInvariant() ?? string.Empty;

        input.Name = input.Name?.Trim() ?? string.Empty;

        input.Description = NormalizeOptionalValue(
            input.Description
        );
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
}
