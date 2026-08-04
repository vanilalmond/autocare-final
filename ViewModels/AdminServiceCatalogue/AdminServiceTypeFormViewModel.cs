using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.AdminServiceCatalogue;

// Purpose:
// Defines the view-model contract used by AutoCare's admin service catalogue user interface
// to present or collect information related to admin service type form.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class AdminServiceTypeFormViewModel
{
    // Purpose:
    // Stores the unique identifier for the related service type record.
    public Guid ServiceTypeId { get; set; }

    // Purpose:
    // Carries the service code value between the MVC controller and Razor view.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(30, MinimumLength = 3)]
    [Display(Name = "Service Code")]
    public string ServiceCode { get; set; } = string.Empty;

    // Purpose:
    // Stores the name displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(120, MinimumLength = 2)]
    [Display(Name = "Service Name")]
    public string Name { get; set; } = string.Empty;

    // Purpose:
    // Stores the description displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(500)]
    public string? Description { get; set; }

    // Purpose:
    // Carries the category value between the MVC controller and Razor view.
    // Validation: The submitted value must be supplied.
    [Required]
    [EnumDataType(typeof(ServiceCategory))]
    public ServiceCategory Category { get; set; }

    // Purpose:
    // Carries the estimated duration minutes value between the MVC controller and Razor view.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(1, 1440)]
    [Display(Name = "Estimated Duration (minutes)")]
    public int EstimatedDurationMinutes { get; set; }

    // Purpose:
    // Carries the base price value between the MVC controller and Razor view.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(typeof(decimal), "0", "999999.99")]
    [Display(Name = "Base Price (MYR)")]
    public decimal BasePrice { get; set; }

    // Purpose:
    // Indicates whether is active is true for the current record or page state.
    public bool IsActive { get; set; }

    // Purpose:
    // Carries the booking usage count value between the MVC controller and Razor view.
    public int BookingUsageCount { get; set; }
}
