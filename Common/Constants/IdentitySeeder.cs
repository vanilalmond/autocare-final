using AutoCare.Common.Constants;
using AutoCare.Models;
using Microsoft.AspNetCore.Identity;

namespace AutoCare.Data;

// Type overview:
// Startup helper that creates required Identity roles and an optional development administrator from configuration.
public static class IdentitySeeder
{
    // Purpose:
    // Ensures every role required by AutoCare authorization policies exists in ASP.NET Identity.
    //
    // Process:
    // Iterates the central role list, checks for each role, creates missing roles, and throws when Identity cannot complete the operation.
    //
    // Returns:
    // Completes after all required roles are present.
    public static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager
    )
    {
        // Step: Process each returned item independently so one collection can be handled in a predictable sequence.
        foreach (var roleName in AppRoles.All)
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            // Step: Await the dependent operation before deciding the next workflow state.
            var result = await roleManager.CreateAsync(
                new IdentityRole(roleName)
            );

            // Step: Handle the expected downstream failure before reading success-only data or changing application state.
            if (!result.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    result.Errors.Select(error => error.Description)
                );

                throw new InvalidOperationException(
                    $"Could not create role '{roleName}': {errors}"
                );
            }
        }
    }

    // Purpose:
    // Creates or updates the optional development administrator defined in configuration.
    //
    // Process:
    // Reads credentials only when development seeding is configured, normalizes the account, creates or updates the user, activates it, assigns the Admin role, and fails fast on Identity errors.
    //
    // Returns:
    // Completes without changes when configuration is absent or after the administrator is ready.
    public static async Task SeedDevelopmentAdminAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration
    )
    {
        var email = configuration["DevelopmentAdmin:Email"];
        var password = configuration["DevelopmentAdmin:Password"];
        var fullName = configuration["DevelopmentAdmin:FullName"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(fullName))
        {
            return;
        }

        // Step: Await the dependent operation before deciding the next workflow state.
        var adminUser = await userManager.FindByEmailAsync(email);

        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                FullName = fullName,
                UserName = email,
                Email = email,
                IsActive = true
            };

            // Step: Await the dependent operation before deciding the next workflow state.
            var createResult = await userManager.CreateAsync(
                adminUser,
                password
            );

            if (!createResult.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    createResult.Errors.Select(error => error.Description)
                );

                throw new InvalidOperationException(
                    $"Could not create development admin: {errors}"
                );
            }
        }

        if (!await userManager.IsInRoleAsync(adminUser, AppRoles.Admin))
        {
            // Step: Await the dependent operation before deciding the next workflow state.
            var roleResult = await userManager.AddToRoleAsync(
                adminUser,
                AppRoles.Admin
            );

            if (!roleResult.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    roleResult.Errors.Select(error => error.Description)
                );

                throw new InvalidOperationException(
                    $"Could not assign ADMIN role: {errors}"
                );
            }
        }
    }
}
