using AutoCare.Common.Constants;
using AutoCare.Data;
using AutoCare.DTOs.AdminUsers;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Services;

// Type overview:
// Implements staff account search, creation, activation, deactivation, and role-management
// workflows using ASP.NET Core Identity.
public class AdminUserManagementService : IAdminUserManagementService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    // Purpose:
    // Initializes AdminUserManagementService and retains the injected dependencies required
    // to perform its work. Implements staff account search, creation, activation,
    // deactivation, and role-management workflows using ASP.NET Core Identity.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates AdminUserManagementService.
    //
    // Inputs:
    // - context: The Entity Framework Core database context used for AutoCare queries and
    // persistence.
    // - userManager: The Identity user whose account or response data is being processed.
    //
    // Process:
    // 1. Stores dependencies supplied by ASP.NET Core dependency injection so later
    // operations can reuse the configured database, Identity, notification, email, logging,
    // or storage components.
    // 2. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    //
    // Returns:
    // - A fully initialized AdminUserManagementService instance ready to execute service
    // operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public AdminUserManagementService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager
    )
    {
        // Step: Retain the injected context dependency so later operations can reuse the
        // configured component.
        _context = context;
        // Step: Retain the injected user manager dependency so later operations can reuse the
        // configured component.
        _userManager = userManager;
    }

    // Purpose:
    // Retrieves a filtered and paginated administrator view of application users together
    // with their roles and profile data.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminUserManagementService abstraction.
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
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 3. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 4. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 5. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 6. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous AdminUsersPage value used by the calling controller, background task,
    // or service.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public async Task<AdminUsersPage> GetUsersAsync(
        string? search,
        string? role,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default
    )
    {
        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var normalizedSearch = NormalizeOptionalValue(search);
        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var normalizedRole = NormalizeRole(role);

        var usersQuery = _userManager.Users
            .AsNoTracking()
            .AsQueryable();

        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            var value = normalizedSearch.ToUpperInvariant();

            usersQuery = usersQuery.Where(user =>
                user.FullName.ToUpper().Contains(value) ||
                (user.Email != null && user.Email.ToUpper().Contains(value))
            );
        }

        var users = await usersQuery
            .OrderBy(user => user.FullName)
            .ThenBy(user => user.Email)
            .ToListAsync(cancellationToken);

        var managedUsers = new List<AdminManagedUser>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);

            // Step: Validate whether the optional or required text contains a usable value
            // before continuing.
            if (!string.IsNullOrWhiteSpace(normalizedRole) &&
                !roles.Contains(
                    normalizedRole,
                    StringComparer.OrdinalIgnoreCase
                ))
            {
                continue;
            }

            managedUsers.Add(new AdminManagedUser
            {
                User = user,
                Roles = roles
                    .OrderBy(roleName => roleName)
                    .ToList()
            });
        }

        var totalCount = managedUsers.Count;

        var pageItems = managedUsers
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        // Step: Map the approved fields into the result contract returned to the caller.
        return new AdminUsersPage
        {
            Items = pageItems,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    // Purpose:
    // Retrieves one user and role details for administrator review.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminUserManagementService abstraction.
    //
    // Inputs:
    // - userId: The authenticated application user ID used for ownership, authorization, or
    // audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 4. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous AdminManagedUser? value used by the calling controller, background
    // task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    public async Task<AdminManagedUser?> GetUserAsync(
        string userId,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        var user = await _userManager.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                existingUser => existingUser.Id == userId,
                cancellationToken
            );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (user is null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);

        return new AdminManagedUser
        {
            User = user,
            Roles = roles
                .OrderBy(roleName => roleName)
                .ToList()
        };
    }

    // Purpose:
    // Creates an administrator, manager, or mechanic account through ASP.NET Core Identity
    // after validating role, email, and profile data.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminUserManagementService abstraction.
    //
    // Inputs:
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<AdminUserOperationResult> representing either the successful workflow value or
    // a stable expected failure.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public async Task<AdminUserOperationResult> CreateStaffUserAsync(
        CreateStaffUserRequest request,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var email = NormalizeEmail(request.Email);
        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var role = NormalizeRole(request.Role);

        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(request.FullName) ||
            // Step: Load the Identity account using the supplied identifier before applying
            // account or role rules.
            !IsStaffRole(role))
        {
            // Step: Load the Identity account using the supplied identifier before applying
            // account or role rules.
            return AdminUserOperationResult.Failed(
                // Step: Load the Identity account using the supplied identifier before
                // applying account or role rules.
                AdminUserManagementFailure.InvalidStaffRole
            );
        }

        // Step: Load the Identity account using the supplied identifier before applying
        // account or role rules.
        var existingUser = await _userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminUserOperationResult.Failed(
                AdminUserManagementFailure.DuplicateEmail
            );
        }

        var user = new ApplicationUser
        {
            FullName = request.FullName.Trim(),
            // Step: Create the validated staff or customer account through ASP.NET Core
            // Identity so password hashing and account rules are applied centrally.
            UserName = email,
            // Step: Create the validated staff or customer account through ASP.NET Core
            // Identity so password hashing and account rules are applied centrally.
            Email = email,
            // Step: Create the validated staff or customer account through ASP.NET Core
            // Identity so password hashing and account rules are applied centrally.
            IsActive = true,
            // Step: Create the validated staff or customer account through ASP.NET Core
            // Identity so password hashing and account rules are applied centrally.
            CreatedAt = DateTimeOffset.UtcNow,
            // Step: Create the validated staff or customer account through ASP.NET Core
            // Identity so password hashing and account rules are applied centrally.
            UpdatedAt = DateTimeOffset.UtcNow
        // Step: Create the validated staff or customer account through ASP.NET Core Identity
        // so password hashing and account rules are applied centrally.
        };

        // Step: Create the validated staff or customer account through ASP.NET Core Identity
        // so password hashing and account rules are applied centrally.
        var createResult = await _userManager.CreateAsync(
            user,
            request.Password
        );

        if (!createResult.Succeeded)
        {
            // Step: Assign the canonical application role through ASP.NET Core Identity after
            // account creation or role validation succeeds.
            return AdminUserOperationResult.Failed(
                // Step: Assign the canonical application role through ASP.NET Core Identity
                // after account creation or role validation succeeds.
                AdminUserManagementFailure.IdentityOperationFailed,
                // Step: Assign the canonical application role through ASP.NET Core Identity
                // after account creation or role validation succeeds.
                ToErrors(createResult)
            );
        }

        // Step: Assign the canonical application role through ASP.NET Core Identity after
        // account creation or role validation succeeds.
        var roleResult = await _userManager.AddToRoleAsync(user, role!);

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminUserOperationResult.Failed(
                AdminUserManagementFailure.IdentityOperationFailed,
                ToErrors(roleResult)
            );
        }

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminUserOperationResult.Success(
            new AdminManagedUser
            {
                User = user,
                Roles = new[] { role! }
            }
        );
    }

    // Purpose:
    // Activates or deactivates a user while protecting the current administrator, the last
    // active administrator, and operational mechanic assignments.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminUserManagementService abstraction.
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
    // 1. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<AdminUserOperationResult> representing either the successful workflow value or
    // a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    public async Task<AdminUserOperationResult> UpdateUserStatusAsync(
        string targetUserId,
        string currentAdminUserId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(currentAdminUserId))
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentException(
                "An authenticated administrator is required.",
                nameof(currentAdminUserId)
            );
        }

        // Step: Load the Identity account using the supplied identifier before applying
        // account or role rules.
        if (targetUserId == currentAdminUserId && !request.IsActive)
        {
            // Step: Load the Identity account using the supplied identifier before applying
            // account or role rules.
            return AdminUserOperationResult.Failed(
                // Step: Load the Identity account using the supplied identifier before
                // applying account or role rules.
                AdminUserManagementFailure.CannotDeactivateSelf
            );
        }

        // Step: Load the Identity account using the supplied identifier before applying
        // account or role rules.
        var user = await _userManager.FindByIdAsync(targetUserId);

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (user is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminUserOperationResult.Failed(
                AdminUserManagementFailure.UserNotFound
            );
        }

        var roles = await _userManager.GetRolesAsync(user);

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (!request.IsActive && user.IsActive)
        {
            // Step: Enforce ownership, role, or assignment boundaries before exposing or
            // changing protected data.
            if (roles.Contains(AppRoles.Admin))
            {
                var hasAnotherActiveAdmin =
                    await HasAnotherActiveAdminAsync(
                        user.Id,
                        cancellationToken
                    );

                if (!hasAnotherActiveAdmin)
                {
                    // Step: Return a stable service outcome that the caller can translate
                    // without depending on exception text.
                    return AdminUserOperationResult.Failed(
                        AdminUserManagementFailure.LastActiveAdminProtected
                    );
                }
            }

            // Step: Enforce ownership, role, or assignment boundaries before exposing or
            // changing protected data.
            if (roles.Contains(AppRoles.Mechanic))
            {
                var hasActiveBookings = await HasActiveMechanicBookingsAsync(
                    user.Id,
                    cancellationToken
                );

                if (hasActiveBookings)
                {
                    // Step: Return a stable service outcome that the caller can translate
                    // without depending on exception text.
                    return AdminUserOperationResult.Failed(
                        AdminUserManagementFailure.MechanicHasActiveBookings
                    );
                }
            }
        }

        // Step: Persist the validated Identity account changes through UserManager.
        if (user.IsActive != request.IsActive)
        {
            // Step: Persist the validated Identity account changes through UserManager.
            user.IsActive = request.IsActive;
            // Step: Persist the validated Identity account changes through UserManager.
            user.UpdatedAt = DateTimeOffset.UtcNow;

            // Step: Persist the validated Identity account changes through UserManager.
            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return AdminUserOperationResult.Failed(
                    AdminUserManagementFailure.IdentityOperationFailed,
                    ToErrors(updateResult)
                );
            }
        }

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminUserOperationResult.Success(
            new AdminManagedUser
            {
                User = user,
                Roles = roles
                    .OrderBy(roleName => roleName)
                    .ToList()
            }
        );
    }

    // Purpose:
    // Changes a staff user role while protecting administrative continuity and mechanic
    // workflows that still depend on the current role.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminUserManagementService abstraction.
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
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 3. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 4. Starts a database transaction when several related changes must either all succeed
    // or all roll back.
    // 5. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 6. Commits the transaction only after all related database operations complete
    // successfully.
    // 7. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<AdminUserOperationResult> representing either the successful workflow value or
    // a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    public async Task<AdminUserOperationResult> UpdateUserRoleAsync(
        string targetUserId,
        string currentAdminUserId,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(currentAdminUserId))
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentException(
                "An authenticated administrator is required.",
                nameof(currentAdminUserId)
            );
        }

        // Step: Enforce ownership, role, or assignment boundaries before exposing or changing
        // protected data.
        if (targetUserId == currentAdminUserId)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminUserOperationResult.Failed(
                AdminUserManagementFailure.CannotChangeOwnRole
            );
        }

        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var targetRole = NormalizeRole(request.Role);

        // Step: Load the Identity account using the supplied identifier before applying
        // account or role rules.
        if (!IsSupportedRole(targetRole))
        {
            // Step: Load the Identity account using the supplied identifier before applying
            // account or role rules.
            return AdminUserOperationResult.Failed(
                // Step: Load the Identity account using the supplied identifier before
                // applying account or role rules.
                AdminUserManagementFailure.InvalidUserRole
            );
        }

        // Step: Load the Identity account using the supplied identifier before applying
        // account or role rules.
        var user = await _userManager.FindByIdAsync(targetUserId);

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (user is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminUserOperationResult.Failed(
                AdminUserManagementFailure.UserNotFound
            );
        }

        var currentRoles = await _userManager.GetRolesAsync(user);

        var alreadyHasExactlyTargetRole =
            currentRoles.Count == 1 &&
            currentRoles.Contains(
                targetRole!,
                StringComparer.OrdinalIgnoreCase
            );

        // Step: Enforce ownership, role, or assignment boundaries before exposing or changing
        // protected data.
        if (alreadyHasExactlyTargetRole)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminUserOperationResult.Success(
                new AdminManagedUser
                {
                    User = user,
                    Roles = currentRoles.ToList()
                }
            );
        }

        var currentlyAdmin = currentRoles.Contains(AppRoles.Admin);
        var currentlyMechanic = currentRoles.Contains(AppRoles.Mechanic);

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (currentlyAdmin &&
            !string.Equals(
                targetRole,
                AppRoles.Admin,
                StringComparison.OrdinalIgnoreCase
            ) &&
            user.IsActive)
        {
            var hasAnotherActiveAdmin =
                await HasAnotherActiveAdminAsync(
                    user.Id,
                    cancellationToken
                );

            if (!hasAnotherActiveAdmin)
            {
                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return AdminUserOperationResult.Failed(
                    AdminUserManagementFailure.LastActiveAdminProtected
                );
            }
        }

        // Step: Enforce ownership, role, or assignment boundaries before exposing or changing
        // protected data.
        if (currentlyMechanic &&
            !string.Equals(
                targetRole,
                AppRoles.Mechanic,
                StringComparison.OrdinalIgnoreCase
            ))
        {
            var hasActiveBookings = await HasActiveMechanicBookingsAsync(
                user.Id,
                cancellationToken
            );

            if (hasActiveBookings)
            {
                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return AdminUserOperationResult.Failed(
                    AdminUserManagementFailure.MechanicHasActiveBookings
                );
            }

            var hasServiceCentreAssignments =
                await HasServiceCentreMechanicAssignmentsAsync(
                    user.Id,
                    cancellationToken
                );

            if (hasServiceCentreAssignments)
            {
                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return AdminUserOperationResult.Failed(
                    // Step: Begin a database transaction so all related state changes succeed
                    // or roll back together.
                    AdminUserManagementFailure
                        .MechanicHasServiceCentreAssignments
                );
            }
        }

        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        await using var transaction = await _context.Database
            .BeginTransactionAsync(cancellationToken);

        // Step: Enforce ownership, role, or assignment boundaries before exposing or changing
        // protected data.
        if (currentRoles.Count > 0)
        {
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            var removeResult = await _userManager.RemoveFromRolesAsync(
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                user,
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                currentRoles
            );

            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            if (!removeResult.Succeeded)
            {
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                await transaction.RollbackAsync(cancellationToken);

                // Step: Assign the canonical application role through ASP.NET Core Identity
                // after account creation or role validation succeeds.
                return AdminUserOperationResult.Failed(
                    // Step: Assign the canonical application role through ASP.NET Core
                    // Identity after account creation or role validation succeeds.
                    AdminUserManagementFailure.IdentityOperationFailed,
                    // Step: Assign the canonical application role through ASP.NET Core
                    // Identity after account creation or role validation succeeds.
                    ToErrors(removeResult)
                );
            }
        }

        // Step: Roll back the transaction so a partial workflow change is not left in the
        // database.
        var addResult = await _userManager.AddToRoleAsync(
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            user,
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            targetRole!
        );

        // Step: Roll back the transaction so a partial workflow change is not left in the
        // database.
        if (!addResult.Succeeded)
        {
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            await transaction.RollbackAsync(cancellationToken);

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminUserOperationResult.Failed(
                // Step: Persist the validated Identity account changes through UserManager.
                AdminUserManagementFailure.IdentityOperationFailed,
                // Step: Persist the validated Identity account changes through UserManager.
                ToErrors(addResult)
            );
        }

        // Step: Roll back the transaction so a partial workflow change is not left in the
        // database.
        user.UpdatedAt = DateTimeOffset.UtcNow;

        // Step: Roll back the transaction so a partial workflow change is not left in the
        // database.
        var updateResult = await _userManager.UpdateAsync(user);

        // Step: Roll back the transaction so a partial workflow change is not left in the
        // database.
        if (!updateResult.Succeeded)
        {
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            await transaction.RollbackAsync(cancellationToken);

            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            return AdminUserOperationResult.Failed(
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                AdminUserManagementFailure.IdentityOperationFailed,
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                ToErrors(updateResult)
            );
        }

        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        await transaction.CommitAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminUserOperationResult.Success(
            new AdminManagedUser
            {
                User = user,
                Roles = new[] { targetRole! }
            }
        );
    }

    // Purpose:
    // Checks whether another active administrator exists before the current administrator is
    // deactivated or demoted.
    //
    // Called by:
    // Other methods inside AdminUserManagementService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - excludedUserId: The application user ID used to identify the relevant excluded.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous bool value used by the calling controller, background task, or
    // service.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private async Task<bool> HasAnotherActiveAdminAsync(
        string excludedUserId,
        CancellationToken cancellationToken
    )
    {
        var admins = await _userManager.GetUsersInRoleAsync(
            AppRoles.Admin
        );

        cancellationToken.ThrowIfCancellationRequested();

        return admins.Any(admin =>
            admin.Id != excludedUserId &&
            admin.IsActive
        );
    }

    // Purpose:
    // Checks whether a mechanic has active assigned bookings that prevent deactivation or
    // role removal.
    //
    // Called by:
    // Other methods inside AdminUserManagementService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - mechanicUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous bool value used by the calling controller, background task, or
    // service.
    //
    // Expected failure cases:
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    private Task<bool> HasActiveMechanicBookingsAsync(
        string mechanicUserId,
        CancellationToken cancellationToken
    )
    {
        return _context.BookingAssignments
            .AsNoTracking()
            .AnyAsync(assignment =>
                assignment.MechanicUserId == mechanicUserId &&
                (
                    assignment.Booking.Status == BookingStatus.Assigned ||
                    assignment.Booking.Status == BookingStatus.InProgress
                ),
                cancellationToken
            );
    }

    // Purpose:
    // Checks whether a mechanic still has service-centre assignments that must be removed
    // first.
    //
    // Called by:
    // Other methods inside AdminUserManagementService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - mechanicUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous bool value used by the calling controller, background task, or
    // service.
    //
    // Expected failure cases:
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    private Task<bool> HasServiceCentreMechanicAssignmentsAsync(
        string mechanicUserId,
        CancellationToken cancellationToken
    )
    {
        return _context.ServiceCentreMechanicAssignments
            .AsNoTracking()
            .AnyAsync(
                assignment => assignment.MechanicUserId == mechanicUserId,
                cancellationToken
            );
    }

    // Purpose:
    // Determines whether a role is one of the staff roles allowed by the user-management
    // workflow.
    //
    // Called by:
    // Other methods inside AdminUserManagementService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - role: The role value required by this operation.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A bool used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static bool IsStaffRole(string? role)
    {
        return string.Equals(
            role,
            AppRoles.Mechanic,
            StringComparison.OrdinalIgnoreCase
        ) ||
        string.Equals(
            role,
            AppRoles.Manager,
            StringComparison.OrdinalIgnoreCase
        );
    }

    // Purpose:
    // Determines whether a role name is recognized by AutoCare.
    //
    // Called by:
    // Other methods inside AdminUserManagementService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - role: The role value required by this operation.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A bool used by the calling workflow.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    private static bool IsSupportedRole(string? role)
    {
        return !string.IsNullOrWhiteSpace(role) &&
               AppRoles.All.Contains(
                   role,
                   StringComparer.OrdinalIgnoreCase
               );
    }

    // Purpose:
    // Converts a supplied role name into AutoCare’s canonical role value.
    //
    // Called by:
    // Other methods inside AdminUserManagementService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - role: The role value required by this operation.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string? used by the calling workflow.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    private static string? NormalizeRole(string? role)
    {
        return string.IsNullOrWhiteSpace(role)
            ? null
            : role.Trim().ToUpperInvariant();
    }

    // Purpose:
    // Trims optional text and converts empty input to null so storage and comparisons remain
    // consistent.
    //
    // Called by:
    // Other methods inside AdminUserManagementService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - value: The successful value to store in the operation result.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string? used by the calling workflow.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    private static string? NormalizeOptionalValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    // Purpose:
    // Trims and lowercases an email address so Identity and uniqueness comparisons use a
    // consistent representation.
    //
    // Called by:
    // Other methods inside AdminUserManagementService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - email: The email address or message value used by the authentication or email
    // workflow.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static string NormalizeEmail(string? email)
    {
        return email?.Trim().ToLowerInvariant() ?? string.Empty;
    }

    // Purpose:
    // Converts ASP.NET Core Identity errors into the simplified validation messages returned
    // by the service.
    //
    // Called by:
    // Other methods inside AdminUserManagementService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - identityResult: The identity result value required by this operation.
    //
    // Process:
    // 1. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A IReadOnlyDictionary<string, string[]> used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static IReadOnlyDictionary<string, string[]> ToErrors(
        IdentityResult identityResult
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return identityResult.Errors
            .GroupBy(error => error.Code)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(error => error.Description)
                    .ToArray()
            );
    }
}
