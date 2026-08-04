using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Auth;

// Purpose:
// Defines the API request contract used when registering a new customer account before email verification.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class RegisterRequest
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

    // Contact telephone number supplied during customer registration.
    // Validation: The value is required; length cannot exceed 30 characters; the value must have a valid telephone-number format.
    [Required]
    [Phone]
    [StringLength(30)]
    public string PhoneNumber { get; set; } = string.Empty;

    // Password supplied for authentication or initial account creation.
    // Validation: The value is required; length must be between 8 and 100 characters.
    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}
