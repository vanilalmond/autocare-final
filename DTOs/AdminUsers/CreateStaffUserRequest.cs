using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.AdminUsers;

// Purpose:
// Defines the API request contract used when creating a mechanic or manager staff account.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class CreateStaffUserRequest
{
    // Display name of the user or staff member.
    // Validation: The value is required; length must be between 2 and 120 characters.
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    // Email address used for identification, communication, or authentication.
    // Validation: The value is required; the value must have a valid email-address format.
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    // Password supplied for authentication or initial account creation.
    // Validation: The value is required; length must be between 8 and 100 characters.
    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    // Application role that controls the permissions assigned to the user.
    // Validation: The value is required; the value must match one of the explicitly permitted application roles.
    [Required]
    [RegularExpression(
        "^(MECHANIC|MANAGER)$",
        ErrorMessage = "Role must be MECHANIC or MANAGER."
    )]
    public string Role { get; set; } = string.Empty;
}
