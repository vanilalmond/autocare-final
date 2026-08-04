using AutoCare.Models.Enums;

namespace AutoCare.DTOs.RescheduleRequests;

// Purpose:
// Defines the public response contract for booking reschedule.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class BookingRescheduleRequestResponse
{
    // Unique identifier of the booking reschedule request.
    public Guid BookingRescheduleRequestId { get; set; }

    // Unique identifier of the booking associated with this contract.
    public Guid BookingId { get; set; }

    // Human-readable booking reference displayed to users and support staff.
    public string BookingReference { get; set; } = string.Empty;

    // Registration number of the vehicle associated with the booking.
    public string VehicleRegistrationNumber { get; set; } = string.Empty;

    // Display name of the customer associated with the record.
    public string CustomerFullName { get; set; } = string.Empty;

    // Email address of the customer who owns the booking.
    public string CustomerEmail { get; set; } = string.Empty;

    // Appointment date and time requested by the customer.
    public DateTimeOffset RequestedAppointmentAt { get; set; }

    // Customer-provided explanation for requesting the change.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? CustomerReason { get; set; }

    // Current lifecycle status of the represented record.
    public BookingRescheduleRequestStatus Status { get; set; }

    // Optional notes recorded by the administrator when deciding the request.
    public string? AdminDecisionNotes { get; set; }

    // Display name of the administrator who approved or rejected the request.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? DecidedByAdminFullName { get; set; }

    // UTC timestamp indicating when an administrator decided the request.
    public DateTimeOffset? DecidedAt { get; set; }

    // UTC timestamp indicating when cancellation was recorded.
    public DateTimeOffset? CancelledAt { get; set; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }

    // UTC timestamp indicating when the represented record was last modified.
    public DateTimeOffset UpdatedAt { get; set; }
}
