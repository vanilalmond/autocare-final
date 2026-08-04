using AutoCare.DTOs.AdminUsers;

namespace AutoCare.Services;

// Type overview:
// Maps Identity user and role data into the user-management response contract.
public static class AdminUserResponseMapper
{
    // Purpose:
    // Maps a media asset entity into the response contract exposed to callers.
    //
    // Called by:
    // Controllers or services when internal entities must be converted into public response
    // DTOs.
    //
    // Inputs:
    // - managedUser: The managed user value required by this operation.
    //
    // Process:
    // 1. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A AdminUserResponse used by the calling workflow.
    //
    // Expected failure cases:
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public static AdminUserResponse ToResponse(
        AdminManagedUser managedUser
    )
    {
        // Step: Map the approved fields into the result contract returned to the caller.
        return new AdminUserResponse
        {
            UserId = managedUser.User.Id,
            FullName = managedUser.User.FullName,
            Email = managedUser.User.Email ?? string.Empty,
            IsActive = managedUser.User.IsActive,
            Roles = managedUser.Roles
                .OrderBy(roleName => roleName)
                .ToList(),
            CreatedAt = managedUser.User.CreatedAt,
            UpdatedAt = managedUser.User.UpdatedAt
        };
    }
}
