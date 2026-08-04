using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.CustomerCare;

// Purpose:
// Defines the view-model contract used by AutoCare's customer care user interface
// to present or collect information related to create maintenance reminder.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CreateMaintenanceReminderViewModel
{
    // Purpose:
    // Stores the unique identifier for the related vehicle record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid VehicleId { get; set; }

    // Purpose:
    // Stores the title displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    // Purpose:
    // Stores the description displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(1000)]
    public string? Description { get; set; }

    // Purpose:
    // Stores the due date timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    [DataType(DataType.Date)]
    [Display(Name = "Due Date")]
    public DateTime? DueDate { get; set; }

    // Purpose:
    // Carries the due mileage value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(0, int.MaxValue)]
    [Display(Name = "Due Mileage (km)")]
    public int? DueMileage { get; set; }

    // Purpose:
    // Stores the unique identifier for the related related booking record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    [Display(Name = "Related Completed Booking")]
    public Guid? RelatedBookingId { get; set; }

    // Purpose:
    // Contains the vehicles displayed or processed by the current page or operation.
    public IReadOnlyList<CustomerVehicleHistoryOptionViewModel> Vehicles { get; set; }
        = Array.Empty<CustomerVehicleHistoryOptionViewModel>();

    public IReadOnlyList<CustomerCompletedBookingOptionViewModel>
        CompletedBookings
    {
        get;
        set;
    } = Array.Empty<CustomerCompletedBookingOptionViewModel>();
}
