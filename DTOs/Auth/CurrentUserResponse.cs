namespace AutoCare.DTOs.Auth;

// Purpose:
// Defines the public response contract for the currently authenticated user.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class CurrentUserResponse
{
    // Identity user ID of the represented account.
    public string UserId { get; set; } = string.Empty;

    // Display name of the user or staff member.
    public string FullName { get; set; } = string.Empty;

    // Email address used for identification, communication, or authentication.
    public string Email { get; set; } = string.Empty;

    // Application roles currently assigned to the user.
    public IList<string> Roles { get; set; } = new List<string>();
}
