using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Auth;

// Purpose:
// Defines the API request contract used when starting the password-reset workflow for an email address.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
//
// The class is sealed because the API contract is not intended to be extended
// through inheritance.
public sealed class ForgotPasswordRequest
{
    // Email address used for identification, communication, or authentication.
    // Validation: The value is required; the value must have a valid email-address format.
    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;
}
