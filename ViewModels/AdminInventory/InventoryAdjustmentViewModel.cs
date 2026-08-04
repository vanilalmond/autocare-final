using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.AdminInventory;

// Purpose:
// Defines the view-model contract used by AutoCare's admin inventory user interface
// to present or collect information related to inventory adjustment.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class InventoryAdjustmentViewModel
{
    // Purpose:
    // Stores the unique identifier for the related inventory record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid InventoryId { get; set; }

    // Purpose:
    // Stores the unique identifier for the related service centre record.
    public Guid ServiceCentreId { get; set; }

    // Purpose:
    // Stores the service centre name displayed to users or submitted as part of the workflow.
    public string ServiceCentreName { get; set; } = string.Empty;

    // Purpose:
    // Carries the part number value between the MVC controller and Razor view.
    public string PartNumber { get; set; } = string.Empty;

    // Purpose:
    // Stores the part name displayed to users or submitted as part of the workflow.
    public string PartName { get; set; } = string.Empty;

    // Purpose:
    // Carries the quantity in stock value between the MVC controller and Razor view.
    public int QuantityInStock { get; set; }

    // Purpose:
    // Carries the reserved quantity value between the MVC controller and Razor view.
    public int ReservedQuantity { get; set; }

    // Purpose:
    // Carries the available quantity value between the MVC controller and Razor view.
    public int AvailableQuantity { get; set; }

    // Purpose:
    // Carries the quantity change value between the MVC controller and Razor view.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(-2147483647, 2147483647)]
    [Display(Name = "Quantity Change")]
    public int QuantityChange { get; set; }

    // Purpose:
    // Stores the notes displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(500)]
    [Display(Name = "Adjustment Notes")]
    public string? Notes { get; set; }
}
