namespace AutoCare.DTOs.Notifications;

// Purpose:
// Defines the public response contract for the number of unread in-app notifications.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class UnreadNotificationCountResponse
{
    // Number of notifications not yet read by the current user.
    public int UnreadCount { get; set; }
}
