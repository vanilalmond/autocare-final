using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Auth;

// Purpose:
// Defines the API request contract used when confirming registration with the six-digit email verification code.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
//
// The class is sealed because the API contract is not intended to be extended
// through inheritance.
public sealed class ConfirmRegistrationOtpRequest
{
    // Unique identifier of the OTP challenge that must be presented during verification.
    // Validation: The value is required.
    [Required]
    public Guid ChallengeId { get; init; }

    // Six-digit one-time verification code sent to the user by email.
    // Validation: The value is required; the value must contain exactly six digits.
    [Required]
    [RegularExpression(
        @"^\d{6}$",
        ErrorMessage = "Enter the 6-digit verification code."
    )]
    public string Code { get; init; } = string.Empty;
}
