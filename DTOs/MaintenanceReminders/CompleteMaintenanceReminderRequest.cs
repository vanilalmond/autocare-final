using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.MaintenanceReminders;

// Purpose:
// Defines the API request contract used when marking a maintenance reminder as completed.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class CompleteMaintenanceReminderRequest
{
    // Optional notes explaining how the reminder or task was completed.
    // Validation: Length cannot exceed 500 characters.
    [StringLength(500)]
    public string? CompletionNotes { get; set; }
}
