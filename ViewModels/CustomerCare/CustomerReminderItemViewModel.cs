using AutoCare.Models.Enums;

namespace AutoCare.ViewModels.CustomerCare;

// Purpose:
// Defines the view-model contract used by AutoCare's customer care user interface
// to present or collect information related to customer reminder item.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CustomerReminderItemViewModel
{
    // Purpose:
    // Stores the unique identifier for the related maintenance reminder record.
    public Guid MaintenanceReminderId { get; init; }

    // Purpose:
    // Stores the unique identifier for the related vehicle record.
    public Guid VehicleId { get; init; }

    // Purpose:
    // Carries the vehicle registration number value between the MVC controller and Razor view.
    public string VehicleRegistrationNumber { get; init; } = string.Empty;

    // Purpose:
    // Carries the current mileage km value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public int? CurrentMileageKm { get; init; }

    // Purpose:
    // Stores the title displayed to users or submitted as part of the workflow.
    public string Title { get; init; } = string.Empty;

    // Purpose:
    // Stores the description displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? Description { get; init; }

    // Purpose:
    // Stores the due date timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? DueDate { get; init; }

    // Purpose:
    // Carries the due mileage value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public int? DueMileage { get; init; }

    // Purpose:
    // Stores the current status value that controls available workflow actions.
    public MaintenanceReminderStatus Status { get; init; }

    // Purpose:
    // Indicates whether is due is true for the current record or page state.
    public bool IsDue { get; init; }

    // Purpose:
    // Stores the is due by date timestamp or date used to track this workflow.
    public bool IsDueByDate { get; init; }

    // Purpose:
    // Indicates whether is due by mileage is true for the current record or page state.
    public bool IsDueByMileage { get; init; }

    // Purpose:
    // Stores the unique identifier for the related related booking record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public Guid? RelatedBookingId { get; init; }

    // Purpose:
    // Carries the related booking reference value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? RelatedBookingReference { get; init; }

    // Purpose:
    // Stores the completed at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? CompletedAt { get; init; }

    // Purpose:
    // Carries the completion notes value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? CompletionNotes { get; init; }
}
