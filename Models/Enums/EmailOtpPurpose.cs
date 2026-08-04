namespace AutoCare.Models.Enums;

// Purpose:
// Defines the supported email otp purpose values used by AutoCare.
//
// Developer guidance:
// These values may be persisted, serialized, compared in business rules, or displayed in the UI.
// Rename or reorder values only after checking database migrations, API contracts, and integrations.
public enum EmailOtpPurpose
{
    // Represents the registration state used by this workflow.
    Registration = 1,
    // Represents the password reset state used by this workflow.
    PasswordReset = 2
}
