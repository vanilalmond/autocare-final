using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.AdminInventory;

// Purpose:
// Defines the view-model contract used by AutoCare's admin inventory user interface
// to present or collect information related to part form.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class PartFormViewModel
{
    // Purpose:
    // Stores the unique identifier for the related part record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public Guid? PartId { get; set; }

    // Purpose:
    // Carries the part number value between the MVC controller and Razor view.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(50, MinimumLength = 1)]
    [Display(Name = "Part Number")]
    public string PartNumber { get; set; } = string.Empty;

    // Purpose:
    // Stores the name displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(150, MinimumLength = 2)]
    [Display(Name = "Part Name")]
    public string Name { get; set; } = string.Empty;

    // Purpose:
    // Carries the category value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(80)]
    public string? Category { get; set; }

    // Purpose:
    // Carries the unit price value between the MVC controller and Razor view.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(typeof(decimal), "0", "9999999999.99")]
    [Display(Name = "Unit Price (RM)")]
    public decimal UnitPrice { get; set; }

    // Purpose:
    // Carries the reorder level value between the MVC controller and Razor view.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(0, int.MaxValue)]
    [Display(Name = "Reorder Level")]
    public int ReorderLevel { get; set; }

    // Purpose:
    // Indicates whether is edit is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    public bool IsEdit => PartId.HasValue;

    // Purpose:
    // Indicates whether is active is true for the current record or page state.
    public bool IsActive { get; set; } = true;
}
