namespace AutoCare.Services;

// Type overview:
// Carries the authenticated user ID and role capabilities used by media authorization checks.
public sealed class MediaAssetAccessContext
{
    // Contains the authenticated application user ID used by media authorization checks.
    public required string UserId { get; init; }

    // Indicates whether the authenticated user has the Customer role.
    public bool IsCustomer { get; init; }

    // Indicates whether the authenticated user has the Mechanic role.
    public bool IsMechanic { get; init; }

    // Indicates whether the authenticated user has the Manager role.
    public bool IsManager { get; init; }

    // Indicates whether the authenticated user has the Admin role.
    public bool IsAdmin { get; init; }

    // Indicates whether the current role may read media for owners beyond the caller’s own records.
    public bool CanReadAllOwners => IsAdmin || IsManager;
}
