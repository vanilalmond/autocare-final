using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Auth;

// Purpose:
// Defines the API request contract used when authenticating a user with an email address and password.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class LoginRequest
{
    // Email address used for identification, communication, or authentication.
    // Validation: The value is required; the value must have a valid email-address format.
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    // Password supplied for authentication or initial account creation.
    // Validation: The value is required.
    [Required]
    public string Password { get; set; } = string.Empty;
}
