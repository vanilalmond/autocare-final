namespace AutoCare.DTOs.Feedback;

// Purpose:
// Defines the public response contract for feedback.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class FeedbackResponse
{
    // Unique identifier of the customer feedback record.
    public Guid ServiceFeedbackId { get; set; }

    // Unique identifier of the booking associated with this contract.
    public Guid BookingId { get; set; }

    // Human-readable booking reference displayed to users and support staff.
    public string BookingReference { get; set; } = string.Empty;

    // Registration number of the vehicle associated with the booking.
    public string VehicleRegistrationNumber { get; set; } = string.Empty;

    // Display name of the customer associated with the record.
    public string CustomerFullName { get; set; } = string.Empty;

    // Customer rating value for the completed service.
    public int Rating { get; set; }

    // Optional free-text comments supplied with the operation or feedback.
    public string? Comments { get; set; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }

    // UTC timestamp indicating when the represented record was last modified.
    public DateTimeOffset UpdatedAt { get; set; }
}
