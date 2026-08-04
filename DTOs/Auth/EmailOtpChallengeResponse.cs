namespace AutoCare.DTOs.Auth;

// Purpose:
// Defines the public response contract for an email OTP challenge issued by the authentication workflow.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
//
// The class is sealed because the API contract is not intended to be extended
// through inheritance.
public sealed class EmailOtpChallengeResponse
{
    // Unique identifier of the OTP challenge that must be presented during verification.
    public Guid ChallengeId { get; init; }

    // UTC timestamp after which the token, challenge, or signed URL is no longer valid.
    public DateTimeOffset ExpiresAt { get; init; }
}
