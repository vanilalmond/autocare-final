using AutoCare.Models.Enums;

namespace AutoCare.DTOs.MechanicBookings;

// Purpose:
// Defines the public response contract for progress update.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class ProgressUpdateResponse
{
    // Unique identifier of a mechanic progress update.
    public Guid ServiceProgressUpdateId { get; set; }
    // Current lifecycle status of the represented record.
    public BookingStatus Status { get; set; }
    // Optional contextual notes associated with the operation or record.
    public string Notes { get; set; } = string.Empty;
    // Display name of the mechanic associated with the booking or update.
    public string MechanicFullName { get; set; } = string.Empty;
    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }
}
