using AutoCare.Common.Constants;
using AutoCare.DTOs.AdminUsers;
using AutoCare.Services;
using AutoCare.ViewModels.AdminUsers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AutoCare.Controllers;

// This MVC controller provides administrator user-management pages. It coordinates staff accounts, roles, account status, and Identity failures.
// Access is intended for Admin users where authorization is declared. The controller keeps HTTP and view concerns here while delegating reusable business rules to services or carefully scoped Entity Framework queries.
// Actions return views, redirects, challenges, or not-found results without exposing internal database details.
[Authorize(Roles = AppRoles.Admin)]
public class AdminUsersController : Controller
{
    private readonly IAdminUserManagementService
        _adminUserManagementService;

    // Purpose:
    // Creates the controller and stores the dependencies required to serve its staff accounts, roles, account status, and Identity failures actions.
    //
    // Used by:
    // ASP.NET Core dependency injection when the MVC controller is instantiated.
    //
    // Inputs:
    // - adminUserManagementService (IAdminUserManagementService): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    public AdminUsersController(
        IAdminUserManagementService adminUserManagementService
    )
    {
        _adminUserManagementService = adminUserManagementService;
    }

    // Purpose:
    // Displays the main staff accounts, roles, account status, and Identity failures page, applying any available filters and pagination before rendering the view.
    //
    // Called by:
    // The GET MVC action for `/AdminUsers/Index` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - search (string?): The value supplied by MVC model binding or by the calling helper.
    // - role (string?): An optional filter or state value used to narrow or control the operation.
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
        string? role,
        int pageNumber = 1
    )
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var page = await _adminUserManagementService.GetUsersAsync(
            search,
            role,
            pageNumber,
            pageSize: 20,
            HttpContext.RequestAborted
        );

        // Render the MVC view with the prepared model and any validation messages.
        return View(new AdminUsersListViewModel
        {
            Users = page.Items,
            Search = search,
            SelectedRole = NormalizeRole(role),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        });
    }

    // Purpose:
    // Loads and displays the detailed record required by the staff accounts, roles, account status, and Identity failures workflow.
    //
    // Called by:
    // The GET MVC action for `/AdminUsers/Details` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - userId (string): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    [HttpGet]
    public async Task<IActionResult> Details(string userId)
    {
        var managedUser = await GetManagedUserOrNullAsync(userId);

        if (managedUser is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(new AdminUserDetailsViewModel
        {
            ManagedUser = managedUser,
            IsCurrentSignedInUser = string.Equals(
                managedUser.User.Id,
                GetCurrentUserId(),
                StringComparison.Ordinal
            )
        });
    }

    // Purpose:
    // Displays the create staff page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminUsers/CreateStaff` under conventional controller routing.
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
    public IActionResult CreateStaff()
    {
        // Render the MVC view with the prepared model and any validation messages.
        return View(new CreateStaffUserViewModel());
    }

    // Purpose:
    // Processes the submitted create staff form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminUsers/CreateStaff` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (CreateStaffUserViewModel): The submitted or prepared model containing the values required by the operation.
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
    public async Task<IActionResult> CreateStaff(
        CreateStaffUserViewModel input
    )
    {
        input.Role = NormalizeRole(input.Role) ?? string.Empty;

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
            var result = await _adminUserManagementService
                .CreateStaffUserAsync(
                    new CreateStaffUserRequest
                    {
                        FullName = input.FullName,
                        Email = input.Email,
                        Password = input.Password,
                        Role = input.Role
                    },
                    HttpContext.RequestAborted
                );

            if (!result.Succeeded)
            {
                AddFailureErrors(result);
                return View(input);
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] =
                "Staff account created successfully.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { userId = result.User!.User.Id }
            );
        }
        // Convert database constraint or save failures into a safe response without exposing internal details.
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The staff account could not be saved. Refresh and try again."
            );

            return View(input);
        }
    }

    // Purpose:
    // Processes the submitted change status form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminUsers/ChangeStatus` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - userId (string): The identifier used to locate and scope the relevant application record.
    // - isActive (bool): An optional filter or state value used to narrow or control the operation.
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
    public async Task<IActionResult> ChangeStatus(
        string userId,
        bool isActive
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var currentAdminUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(currentAdminUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            // Delegate the business operation to the application service that owns its validation and persistence rules.
            var result = await _adminUserManagementService
                .UpdateUserStatusAsync(
                    userId,
                    currentAdminUserId,
                    new UpdateUserStatusRequest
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
                    new { userId }
                );
            }

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] = isActive
                ? "User account activated successfully."
                : "User account deactivated successfully.";

            return RedirectToAction(
                nameof(Details),
                new { userId }
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] =
                "The user changed while this action was being processed. Refresh and try again.";

            return RedirectToAction(
                nameof(Details),
                new { userId }
            );
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] =
                "User status could not be updated. Refresh and try again.";

            return RedirectToAction(
                nameof(Details),
                new { userId }
            );
        }
    }

    // Purpose:
    // Displays the change role page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminUsers/ChangeRole` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - userId (string): The identifier used to locate and scope the relevant application record.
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
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    [HttpGet]
    public async Task<IActionResult> ChangeRole(string userId)
    {
        var managedUser = await GetManagedUserOrNullAsync(userId);

        if (managedUser is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (string.Equals(
            managedUser.User.Id,
            GetCurrentUserId(),
            StringComparison.Ordinal
        ))
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "You cannot change your own role.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { userId }
            );
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(BuildChangeRoleModel(managedUser));
    }

    // Purpose:
    // Processes the submitted change role form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminUsers/ChangeRole` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (ChangeUserRoleViewModel): The submitted or prepared model containing the values required by the operation.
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
    public async Task<IActionResult> ChangeRole(
        ChangeUserRoleViewModel input
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var currentAdminUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(currentAdminUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        var managedUser = await GetManagedUserOrNullAsync(input.UserId);

        if (managedUser is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        input.Role = NormalizeRole(input.Role) ?? string.Empty;
        PopulateChangeRoleModel(input, managedUser);

        if (string.Equals(
            input.UserId,
            currentAdminUserId,
            StringComparison.Ordinal
        ))
        {
            ModelState.AddModelError(
                string.Empty,
                "You cannot change your own role."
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
            var result = await _adminUserManagementService
                .UpdateUserRoleAsync(
                    input.UserId,
                    currentAdminUserId,
                    new UpdateUserRoleRequest
                    {
                        Role = input.Role
                    },
                    HttpContext.RequestAborted
                );

            if (!result.Succeeded)
            {
                AddFailureErrors(result);
                return View(input);
            }

            TempData["SuccessMessage"] =
                "User role updated successfully.";

            return RedirectToAction(
                nameof(Details),
                new { userId = input.UserId }
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The user changed while this role update was being processed. Refresh and try again."
            );

            return View(input);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "User role could not be updated. Refresh and try again."
            );

            return View(input);
        }
    }

    // Purpose:
    // Loads the managed user or null data needed by the surrounding staff accounts, roles, account status, and Identity failures workflow.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - userId (string): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task<AdminManagedUser?> GetManagedUserOrNullAsync(
        string userId
    )
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        return await _adminUserManagementService.GetUserAsync(
            userId,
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
    // - result (AdminUserOperationResult): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    private void AddFailureErrors(AdminUserOperationResult result)
    {
        switch (result.Failure)
        {
            case AdminUserManagementFailure.DuplicateEmail:
                ModelState.AddModelError(
                    nameof(CreateStaffUserViewModel.Email),
                    "An account with this email already exists."
                );
                break;

            case AdminUserManagementFailure.InvalidStaffRole:
                ModelState.AddModelError(
                    nameof(CreateStaffUserViewModel.Role),
                    "New staff accounts can only use MECHANIC or MANAGER."
                );
                break;

            case AdminUserManagementFailure.InvalidUserRole:
                ModelState.AddModelError(
                    nameof(ChangeUserRoleViewModel.Role),
                    "Role must be CUSTOMER, ADMIN, MECHANIC, or MANAGER."
                );
                break;

            case AdminUserManagementFailure.CannotDeactivateSelf:
                ModelState.AddModelError(
                    string.Empty,
                    "You cannot deactivate your own account."
                );
                break;

            case AdminUserManagementFailure.CannotChangeOwnRole:
                ModelState.AddModelError(
                    string.Empty,
                    "You cannot change your own role."
                );
                break;

            case AdminUserManagementFailure.LastActiveAdminProtected:
                ModelState.AddModelError(
                    string.Empty,
                    "At least one active administrator account must remain."
                );
                break;

            case AdminUserManagementFailure.MechanicHasActiveBookings:
                ModelState.AddModelError(
                    string.Empty,
                    "This mechanic has assigned or in-progress bookings and cannot be deactivated or moved to another role."
                );
                break;

            case AdminUserManagementFailure.MechanicHasServiceCentreAssignments:
                ModelState.AddModelError(
                    string.Empty,
                    "Remove this mechanic from service-centre assignments before changing their role."
                );
                break;

            case AdminUserManagementFailure.IdentityOperationFailed:
                AddIdentityErrors(result.Errors);
                break;

            default:
                ModelState.AddModelError(
                    string.Empty,
                    "The user operation could not be completed."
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
    // - failure (AdminUserManagementFailure): The value supplied by MVC model binding or by the calling helper.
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
        AdminUserManagementFailure failure
    )
    {
        return failure switch
        {
            AdminUserManagementFailure.UserNotFound =>
                "User not found.",

            AdminUserManagementFailure.CannotDeactivateSelf =>
                "You cannot deactivate your own account.",

            AdminUserManagementFailure.LastActiveAdminProtected =>
                "At least one active administrator account must remain.",

            AdminUserManagementFailure.MechanicHasActiveBookings =>
                "This mechanic has assigned or in-progress bookings and cannot be deactivated.",

            _ => "The user operation could not be completed."
        };
    }

    // Purpose:
    // Translates a service-layer failure into user-facing ModelState errors while keeping controller error handling consistent.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - errors (IReadOnlyDictionary<string, string[]>?): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    private void AddIdentityErrors(
        IReadOnlyDictionary<string, string[]>? errors
    )
    {
        if (errors is null || errors.Count == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "The identity operation could not be completed."
            );

            return;
        }

        foreach (var error in errors)
        {
            foreach (var message in error.Value)
            {
                ModelState.AddModelError(string.Empty, message);
            }
        }
    }

    // Purpose:
    // Builds a change role model object from existing domain data so the caller can render or return a consistent result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - managedUser (AdminManagedUser): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static ChangeUserRoleViewModel BuildChangeRoleModel(
        AdminManagedUser managedUser
    )
    {
        // Build the request or view model that forms the boundary between domain data and the user interface.
        return new ChangeUserRoleViewModel
        {
            UserId = managedUser.User.Id,
            FullName = managedUser.User.FullName,
            Email = managedUser.User.Email ?? string.Empty,
            IsActive = managedUser.User.IsActive,
            CurrentRoles = managedUser.Roles,
            Role = managedUser.Roles.FirstOrDefault() ??
                AppRoles.Customer
        };
    }

    // Purpose:
    // Populates the change role model with related data and display values required by the form or page.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - input (ChangeUserRoleViewModel): The submitted or prepared model containing the values required by the operation.
    // - managedUser (AdminManagedUser): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static void PopulateChangeRoleModel(
        ChangeUserRoleViewModel input,
        AdminManagedUser managedUser
    )
    {
        input.FullName = managedUser.User.FullName;
        input.Email = managedUser.User.Email ?? string.Empty;
        input.IsActive = managedUser.User.IsActive;
        input.CurrentRoles = managedUser.Roles;
    }

    // Purpose:
    // Normalizes optional user-entered text so blank values and surrounding whitespace are handled consistently before validation or persistence.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - role (string?): An optional filter or state value used to narrow or control the operation.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static string? NormalizeRole(string? role)
    {
        return string.IsNullOrWhiteSpace(role)
            ? null
            : role.Trim().ToUpperInvariant();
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
