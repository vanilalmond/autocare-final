namespace AutoCare.Common.Constants;

// Type overview:
// Single source of truth for role names used by authorization attributes, Identity seeding, and role-aware navigation.
public static class AppRoles
{
    // Stable ASP.NET Identity role name for users operating as customers.
    public const string Customer = "CUSTOMER";
    // Stable ASP.NET Identity role name for users operating as admins.
    public const string Admin = "ADMIN";
    // Stable ASP.NET Identity role name for users operating as mechanics.
    public const string Mechanic = "MECHANIC";
    // Stable ASP.NET Identity role name for users operating as managers.
    public const string Manager = "MANAGER";

    // Complete list of AutoCare role names used when seeding or iterating authorization roles.
    public static readonly string[] All =
    {
        Customer,
        Admin,
        Mechanic,
        Manager
    };
}
