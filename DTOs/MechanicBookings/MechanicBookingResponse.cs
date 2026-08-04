using AutoCare.DTOs.Bookings;
using AutoCare.Models.Enums;

namespace AutoCare.DTOs.MechanicBookings;

// Purpose:
// Defines the public response contract for a booking assigned to a mechanic.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class MechanicBookingResponse
{
    // Unique identifier of the booking associated with this contract.
    public Guid BookingId { get; set; }


    // Human-readable booking reference displayed to users and support staff.
    public string BookingReference { get; set; } = string.Empty;

    // Display name of the customer associated with the record.
    public string CustomerFullName { get; set; } = string.Empty;

    // Email address of the customer who owns the booking.
    public string CustomerEmail { get; set; } = string.Empty;

    // Unique identifier of the vehicle associated with the record.
    public Guid VehicleId { get; set; }

    // Registration number of the vehicle associated with the booking.
    public string VehicleRegistrationNumber { get; set; } = string.Empty;

    // Short display description of the vehicle linked to the booking.
    public string VehicleDescription { get; set; } = string.Empty;

    // Appointment date and time requested by the customer.
    public DateTimeOffset RequestedAppointmentAt { get; set; }

    // Appointment timestamp confirmed by an administrator or manager.
    // This value may be omitted when the related information is unavailable or not applicable.
    public DateTimeOffset? ScheduledAppointmentAt { get; set; }

    // Current lifecycle status of the represented record.
    public BookingStatus Status { get; set; }

    // Optional instructions or concerns entered by the customer.
    public string? CustomerNotes { get; set; }

    // Optional internal notes entered by an administrator for operational context.
    public string? AdminNotes { get; set; }

    // Service items included when an invoice is created.
    public List<BookingServiceItemResponse> ServiceItems { get; set; }
        = new List<BookingServiceItemResponse>();

    // Chronological mechanic updates recorded while the service was being completed.
    public List<ProgressUpdateResponse> ProgressUpdates { get; set; }
        = new List<ProgressUpdateResponse>();

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }

    // UTC timestamp indicating when the represented record was last modified.
    public DateTimeOffset UpdatedAt { get; set; }


}
