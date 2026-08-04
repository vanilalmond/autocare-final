using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.CustomerCare;

// Purpose:
// Defines the view-model contract used by AutoCare's customer care user interface
// to present or collect information related to complete maintenance reminder.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CompleteMaintenanceReminderViewModel
{
    // Purpose:
    // Stores the unique identifier for the related maintenance reminder record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid MaintenanceReminderId { get; set; }

    // Display-only data populated by CustomerCareController.
    // It is not posted by CompleteReminder.cshtml and must not
    // participate in POST model validation.
    // Purpose:
    // Carries the reminder value between the MVC controller and Razor view.
    [ValidateNever]
    public CustomerReminderItemViewModel Reminder { get; set; } = null!;

    // Purpose:
    // Carries the completion notes value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(500)]
    [Display(Name = "Completion Notes")]
    public string? CompletionNotes { get; set; }
}
