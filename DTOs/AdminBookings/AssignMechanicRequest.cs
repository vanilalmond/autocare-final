using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.AdminBookings;

// Purpose:
// Defines the API request contract used when assigning a mechanic to a confirmed booking.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class AssignMechanicRequest
{
    // Identity user ID of the mechanic selected or assigned to the booking.
    // Validation: The value is required.
    [Required]
    public string MechanicUserId { get; set; } = string.Empty;

    // Optional instructions or context supplied when assigning the mechanic.
    // Validation: Length cannot exceed 500 characters.
    [StringLength(500)]
    public string? AssignmentNotes { get; set; }
}
