using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Bookings;

// Purpose:
// Defines the API request contract used when creating a new service booking for a customer vehicle.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class CreateBookingRequest
{
    // Unique identifier of the vehicle associated with the record.
    // Validation: The value is required.
    [Required]
    public Guid VehicleId { get; set; }

    // Unique identifier of the service centre associated with the record.
    // Validation: The value is required.
    [Required]
    public Guid ServiceCentreId { get; set; }

    // Appointment date and time requested by the customer.
    // Validation: The value is required.
    [Required]
    public DateTimeOffset RequestedAppointmentAt { get; set; }

    // Identifiers of the services selected for the new booking.
    // Validation: The value is required; at least 1 item must be supplied.
    [Required]
    [MinLength(1)]
    public List<Guid> ServiceTypeIds { get; set; } = new List<Guid>();

    // Optional instructions or concerns entered by the customer.
    // Validation: Length cannot exceed 1000 characters.
    [StringLength(1000)]
    public string? CustomerNotes { get; set; }
}
