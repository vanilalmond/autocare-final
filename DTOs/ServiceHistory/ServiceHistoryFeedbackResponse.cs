namespace AutoCare.DTOs.ServiceHistory;

// Purpose:
// Defines the public response contract for feedback associated with a completed service.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class ServiceHistoryFeedbackResponse
{
    // Unique identifier of the customer feedback record.
    public Guid ServiceFeedbackId { get; set; }

    // Customer rating value for the completed service.
    public int Rating { get; set; }

    // Optional free-text comments supplied with the operation or feedback.
    public string? Comments { get; set; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }

    // UTC timestamp indicating when the represented record was last modified.
    public DateTimeOffset UpdatedAt { get; set; }
}
