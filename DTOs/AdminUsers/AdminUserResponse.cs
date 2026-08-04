namespace AutoCare.DTOs.AdminUsers;

// Purpose:
// Defines the public response contract for user-account information required by administrators.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class AdminUserResponse
{
    // Identity user ID of the represented account.
    public string UserId { get; set; } = string.Empty;

    // Display name of the user or staff member.
    public string FullName { get; set; } = string.Empty;

    // Email address used for identification, communication, or authentication.
    public string Email { get; set; } = string.Empty;

    // Indicates whether the represented account or catalogue record is available for current
    // operations.
    public bool IsActive { get; set; }

    // Application roles currently assigned to the user.
    public List<string> Roles { get; set; } = new();

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }

    // UTC timestamp indicating when the represented record was last modified.
    public DateTimeOffset UpdatedAt { get; set; }
}
