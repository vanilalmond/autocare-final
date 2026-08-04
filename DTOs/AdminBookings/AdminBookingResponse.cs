using AutoCare.DTOs.Bookings;
using AutoCare.Models.Enums;

namespace AutoCare.DTOs.AdminBookings;

// Purpose:
// Defines the public response contract for booking information required by administrators.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class AdminBookingResponse
{
    // Unique identifier of the booking associated with this contract.
    public Guid BookingId { get; set; }

    // Human-readable booking reference displayed to users and support staff.
    public string BookingReference { get; set; } = string.Empty;

    // Identity user ID of the customer who owns the booking.
    public string CustomerUserId { get; set; } = string.Empty;

    // Display name of the customer associated with the record.
    public string CustomerFullName { get; set; } = string.Empty;

    // Email address of the customer who owns the booking.
    public string CustomerEmail { get; set; } = string.Empty;

    // Unique identifier of the vehicle associated with the record.
    public Guid VehicleId { get; set; }

    // Registration number of the vehicle associated with the booking.
    public string VehicleRegistrationNumber { get; set; } = string.Empty;

    // Unique identifier of the service centre associated with the record.
    // This value may be omitted when the related information is unavailable or not applicable.
    public Guid? ServiceCentreId { get; set; }

    // Display name of the selected service centre.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? ServiceCentreName { get; set; }

    // City of the selected service centre.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? ServiceCentreCity { get; set; }

    // Formatted address of the selected service centre.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? ServiceCentreAddress { get; set; }

    // Appointment date and time requested by the customer.
    public DateTimeOffset RequestedAppointmentAt { get; set; }

    // Appointment timestamp confirmed by an administrator or manager.
    // This value may be omitted when the related information is unavailable or not applicable.
    public DateTimeOffset? ScheduledAppointmentAt { get; set; }

    // Identifier of the unresolved reschedule request, when one exists.
    public Guid? PendingRescheduleRequestId { get; set; }

    // New appointment time proposed by the currently pending reschedule request.
    // This value may be omitted when the related information is unavailable or not applicable.
    public DateTimeOffset? PendingRescheduleAppointmentAt { get; set; }

    // Customer explanation attached to the currently pending reschedule request.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? PendingRescheduleReason { get; set; }

    // Current lifecycle status of the represented record.
    public BookingStatus Status { get; set; }

    // Optional instructions or concerns entered by the customer.
    public string? CustomerNotes { get; set; }

    // Optional internal notes entered by an administrator for operational context.
    public string? AdminNotes { get; set; }

    // Reason recorded when the booking or recommendation was cancelled.
    public string? CancellationReason { get; set; }

    // Required explanation recorded when an administrator rejects the request.
    public string? RejectionReason { get; set; }

    // Identity user ID of the mechanic selected or assigned to the booking.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? MechanicUserId { get; set; }

    // Display name of the mechanic associated with the booking or update.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? MechanicFullName { get; set; }

    // Optional instructions or context supplied when assigning the mechanic.
    public string? AssignmentNotes { get; set; }

    // UTC timestamp indicating when the mechanic assignment was created.
    public DateTimeOffset? AssignedAt { get; set; }

    // Combined estimated price of all selected services.
    public decimal TotalEstimatedPrice { get; set; }

    // Combined expected duration of all selected services.
    public int TotalEstimatedDurationMinutes { get; set; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }

    // Services included in the booking or service-history entry.
    public List<BookingServiceItemResponse> Services { get; set; }
        = new List<BookingServiceItemResponse>();
}
