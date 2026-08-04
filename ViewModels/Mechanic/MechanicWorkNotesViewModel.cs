using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.Mechanic;

// Purpose:
// Defines the view-model contract used by AutoCare's mechanic user interface
// to present or collect information related to mechanic work notes.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class MechanicWorkNotesViewModel
{
    // Purpose:
    // Stores the unique identifier for the related booking record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid BookingId { get; set; }

    // Purpose:
    // Carries the booking reference value between the MVC controller and Razor view.
    public string BookingReference { get; set; } = string.Empty;

    // Purpose:
    // Carries the vehicle registration number value between the MVC controller and Razor view.
    public string VehicleRegistrationNumber { get; set; } = string.Empty;

    // Purpose:
    // Carries the action title value between the MVC controller and Razor view.
    public string ActionTitle { get; set; } = string.Empty;

    // Purpose:
    // Carries the action description value between the MVC controller and Razor view.
    public string ActionDescription { get; set; } = string.Empty;

    // Purpose:
    // Carries the submit button text value between the MVC controller and Razor view.
    public string SubmitButtonText { get; set; } = string.Empty;

    // Purpose:
    // Indicates whether is completion action is true for the current record or page state.
    public bool IsCompletionAction { get; set; }

    // Purpose:
    // Stores the notes displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(1000, MinimumLength = 3)]
    [Display(Name = "Work Notes")]
    public string Notes { get; set; } = string.Empty;
}
