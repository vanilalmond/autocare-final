using AutoCare.Models.Enums;

namespace AutoCare.DTOs.ManagerDashboard;

// Purpose:
// Defines the public response contract for a recent booking displayed on the manager dashboard.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class RecentBookingResponse
{
    // Unique identifier of the booking associated with this contract.
    public Guid BookingId { get; set; }

    // Human-readable booking reference displayed to users and support staff.
    public string BookingReference { get; set; } = string.Empty;

    // Display name of the customer associated with the record.
    public string CustomerFullName { get; set; } = string.Empty;

    // Registration number of the vehicle associated with the booking.
    public string VehicleRegistrationNumber { get; set; } = string.Empty;

    // Current lifecycle status of the represented record.
    public BookingStatus Status { get; set; }

    // Appointment timestamp confirmed by an administrator or manager.
    // This value may be omitted when the related information is unavailable or not applicable.
    public DateTimeOffset? ScheduledAppointmentAt { get; set; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }
}
