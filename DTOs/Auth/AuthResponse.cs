namespace AutoCare.DTOs.Auth;

// Purpose:
// Defines the public response contract for authentication result and authenticated-user information.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class AuthResponse
{
    // JWT access token that the client sends with later authenticated API requests.
    public string AccessToken { get; set; } = string.Empty;

    // UTC timestamp after which the token, challenge, or signed URL is no longer valid.
    public DateTimeOffset ExpiresAt { get; set; }

    // Identity user ID of the represented account.
    public string UserId { get; set; } = string.Empty;

    // Display name of the user or staff member.
    public string FullName { get; set; } = string.Empty;

    // Email address used for identification, communication, or authentication.
    public string Email { get; set; } = string.Empty;

    // Application roles currently assigned to the user.
    public IList<string> Roles { get; set; } = new List<string>();
}
