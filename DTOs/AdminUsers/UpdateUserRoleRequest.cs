using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.AdminUsers;

// Purpose:
// Defines the API request contract used when changing the application role assigned to a user account.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class UpdateUserRoleRequest
{
    // Application role that controls the permissions assigned to the user.
    // Validation: The value is required; the value must match one of the explicitly permitted application roles.
    [Required]
    [RegularExpression(
        "^(CUSTOMER|ADMIN|MECHANIC|MANAGER)$",
        ErrorMessage =
            "Role must be CUSTOMER, ADMIN, MECHANIC, or MANAGER."
    )]
    public string Role { get; set; } = string.Empty;
}
