using AutoCare.Models.Enums;

namespace AutoCare.Models;

// Purpose:
// Represents the email otp challenge domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class EmailOtpChallenge
{
    // Purpose:
    // Stores the unique identifier for the related email otp challenge record.
    public Guid EmailOtpChallengeId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the purpose value used by the email otp challenge contract.
    public EmailOtpPurpose Purpose { get; set; }

    // Purpose:
    // Stores the email value used by the email otp challenge contract.
    public string Email { get; set; } = string.Empty;

    // Purpose:
    // Stores the unique identifier for the related user record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? UserId { get; set; }

    // Purpose:
    // Stores the code hash value used by the email otp challenge contract.
    public string CodeHash { get; set; } = string.Empty;

    // Purpose:
    // Stores the expires at timestamp or date used to track this workflow.
    public DateTimeOffset ExpiresAt { get; set; }

    // Purpose:
    // Stores the consumed at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? ConsumedAt { get; set; }

    // Purpose:
    // Stores the attempt count value used by the email otp challenge contract.
    public int AttemptCount { get; set; }

    // Purpose:
    // Stores the send count value used by the email otp challenge contract.
    public int SendCount { get; set; } = 1;

    // Purpose:
    // Stores the last sent at timestamp or date used to track this workflow.
    public DateTimeOffset LastSentAt { get; set; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // These fields are populated only for a customer registration that has
    // not yet been confirmed. The password is stored as an Identity hash.
    // Purpose:
    // Stores the pending full name displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? PendingFullName { get; set; }

    // Purpose:
    // Stores the pending phone number value used by the email otp challenge contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? PendingPhoneNumber { get; set; }

    // Purpose:
    // Stores the pending password hash value used by the email otp challenge contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? PendingPasswordHash { get; set; }
}
