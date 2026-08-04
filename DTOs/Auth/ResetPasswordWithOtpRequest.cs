using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Auth;

// Purpose:
// Defines the API request contract used when resetting a password after validating an email OTP challenge.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
//
// The class is sealed because the API contract is not intended to be extended
// through inheritance.
public sealed class ResetPasswordWithOtpRequest
{
    // Unique identifier of the OTP challenge that must be presented during verification.
    // Validation: The value is required.
    [Required]
    public Guid ChallengeId { get; init; }

    // Email address used for identification, communication, or authentication.
    // Validation: The value is required; the value must have a valid email-address format.
    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;

    // Six-digit one-time verification code sent to the user by email.
    // Validation: The value is required; the value must contain exactly six digits.
    [Required]
    [RegularExpression(
        @"^\d{6}$",
        ErrorMessage = "Enter the 6-digit verification code."
    )]
    public string Code { get; init; } = string.Empty;

    // Replacement account password submitted during password reset.
    // Validation: The value is required; length must be between 8 and 100 characters.
    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; init; } = string.Empty;

    // Confirmation value that must exactly match the new password.
    // Validation: The value is required; the value must match NewPassword.
    [Required]
    [Compare(
        nameof(NewPassword),
        ErrorMessage = "Password confirmation does not match."
    )]
    public string ConfirmNewPassword { get; init; } = string.Empty;
}
