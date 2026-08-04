using AutoCare.DTOs.AdminUsers;
using AutoCare.Models;

namespace AutoCare.Services;

// Type overview:
// Provides stable named values used to communicate application state or business failures.
// Callers use these values to translate expected outcomes into controlled user or API responses.
public enum AdminUserManagementFailure
{
    // No failure occurred; the operation completed successfully.
    None,
    // The required user record could not be found.
    UserNotFound,
    // A duplicate email prevents creation or update.
    DuplicateEmail,
    // The supplied staff role value does not satisfy the workflow rules.
    InvalidStaffRole,
    // The supplied user role value does not satisfy the workflow rules.
    InvalidUserRole,
    // The current workflow state does not allow the deactivate self operation.
    CannotDeactivateSelf,
    // The current workflow state does not allow the change own role operation.
    CannotChangeOwnRole,
    // Represents the expected failure condition: last active admin protected.
    LastActiveAdminProtected,
    // Represents the expected failure condition: mechanic has active bookings.
    MechanicHasActiveBookings,
    // Represents the expected failure condition: mechanic has service centre assignments.
    MechanicHasServiceCentreAssignments,
    // Represents the expected failure condition: identity operation failed.
    IdentityOperationFailed
}

// Type overview:
// Groups application data or behavior used by the AutoCare service layer.
public sealed class AdminManagedUser
{
    // Contains the user value used or returned by this service-layer type.
    public ApplicationUser User { get; init; } = null!;

    // Contains the roles collection returned by the service.
    public IReadOnlyList<string> Roles { get; init; }
        = Array.Empty<string>();
}

// Type overview:
// Carries one page of admin users records together with pagination metadata.
public sealed class AdminUsersPage
{
    // Contains the records included in the current page.
    public IReadOnlyList<AdminManagedUser> Items { get; init; }
        = Array.Empty<AdminManagedUser>();

    // Contains the one-based page number represented by this result.
    public int PageNumber { get; init; }

    // Contains the maximum number of records requested for this page.
    public int PageSize { get; init; }

    // Contains the total number of matching records before pagination is applied.
    public int TotalCount { get; init; }
}

// Type overview:
// Represents the outcome of the admin user workflow without using exceptions for expected
// business failures.
public sealed class AdminUserOperationResult
{
    // Contains the user value used or returned by this service-layer type.
    public AdminManagedUser? User { get; private init; }

    // Contains the stable business failure code when the operation did not succeed.
    public AdminUserManagementFailure Failure { get; private init; }

    // Contains validation or Identity error messages suitable for returning to the caller.
    public IReadOnlyDictionary<string, string[]>? Errors { get; private init; }

    // Indicates whether the operation completed successfully and a usable result value is available.
    public bool Succeeded =>
        Failure == AdminUserManagementFailure.None &&
        User is not null;

    // Purpose:
    // Creates a successful operation result containing the completed workflow value and a
    // no-failure status.
    //
    // Called by:
    // Other service methods that need to construct a consistent AdminUserOperationResult
    // outcome.
    //
    // Inputs:
    // - user: The user value required by this operation.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A AdminUserOperationResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static AdminUserOperationResult Success(
        AdminManagedUser user
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new AdminUserOperationResult
        {
            User = user,
            Failure = AdminUserManagementFailure.None
        };
    }

    // Purpose:
    // Creates a failed operation result containing the supplied stable business failure code
    // and no successful value.
    //
    // Called by:
    // Other service methods that need to construct a consistent AdminUserOperationResult
    // outcome.
    //
    // Inputs:
    // - failure: The stable service-layer failure value to place in the operation result.
    // - errors: The errors value required by this operation.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A AdminUserOperationResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static AdminUserOperationResult Failed(
        AdminUserManagementFailure failure,
        IReadOnlyDictionary<string, string[]>? errors = null
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new AdminUserOperationResult
        {
            Failure = failure,
            Errors = errors
        };
    }
}

// Type overview:
// Defines the staff-account and role-management contract used by administrator controllers.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface IAdminUserManagementService
{
    // Purpose:
    // Retrieves a filtered and paginated administrator view of application users together
    // with their roles and profile data.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminUserManagementService contract; normally implemented by
    // AdminUserManagementService.
    //
    // Inputs:
    // - search: Optional search text used to narrow the returned records.
    // - role: The role value required by this operation.
    // - pageNumber: A pagination value controlling which records are returned and how many
    // records appear in the page.
    // - pageSize: A pagination value controlling which records are returned and how many
    // records appear in the page.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous AdminUsersPage value used by the calling controller, background task,
    // or service.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminUsersPage> GetUsersAsync(
        string? search,
        string? role,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves one user and role details for administrator review.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminUserManagementService contract; normally implemented by
    // AdminUserManagementService.
    //
    // Inputs:
    // - userId: The authenticated application user ID used for ownership, authorization, or
    // audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous AdminManagedUser? value used by the calling controller, background
    // task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminManagedUser?> GetUserAsync(
        string userId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Creates an administrator, manager, or mechanic account through ASP.NET Core Identity
    // after validating role, email, and profile data.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminUserManagementService contract; normally implemented by
    // AdminUserManagementService.
    //
    // Inputs:
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<AdminUserOperationResult> representing either the successful workflow value or
    // a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminUserOperationResult> CreateStaffUserAsync(
        CreateStaffUserRequest request,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Activates or deactivates a user while protecting the current administrator, the last
    // active administrator, and operational mechanic assignments.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminUserManagementService contract; normally implemented by
    // AdminUserManagementService.
    //
    // Inputs:
    // - targetUserId: The application user ID used to identify the relevant target.
    // - currentAdminUserId: The application user ID used to identify the relevant current
    // admin.
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<AdminUserOperationResult> representing either the successful workflow value or
    // a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminUserOperationResult> UpdateUserStatusAsync(
        string targetUserId,
        string currentAdminUserId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Changes a staff user role while protecting administrative continuity and mechanic
    // workflows that still depend on the current role.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminUserManagementService contract; normally implemented by
    // AdminUserManagementService.
    //
    // Inputs:
    // - targetUserId: The application user ID used to identify the relevant target.
    // - currentAdminUserId: The application user ID used to identify the relevant current
    // admin.
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<AdminUserOperationResult> representing either the successful workflow value or
    // a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminUserOperationResult> UpdateUserRoleAsync(
        string targetUserId,
        string currentAdminUserId,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken = default
    );
}
