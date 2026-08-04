using AutoCare.Models;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.AdminInventory;

// Purpose:
// Defines the view-model contract used by AutoCare's admin inventory user interface
// to present or collect information related to add inventory item.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class AddInventoryItemViewModel
{
    // Purpose:
    // Stores the unique identifier for the related service centre record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid ServiceCentreId { get; set; }

    // Purpose:
    // Stores the service centre name displayed to users or submitted as part of the workflow.
    public string ServiceCentreName { get; set; } = string.Empty;

    // Purpose:
    // Stores the unique identifier for the related part record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value must be supplied.
    [Required(ErrorMessage = "Select a catalogue part.")]
    [Display(Name = "Catalogue Part")]
    public Guid? PartId { get; set; }

    // Purpose:
    // Carries the quantity in stock value between the MVC controller and Razor view.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(0, int.MaxValue)]
    [Display(Name = "Initial Quantity")]
    public int QuantityInStock { get; set; }

    // Purpose:
    // Carries the available parts value between the MVC controller and Razor view.
    public IReadOnlyList<Part> AvailableParts { get; set; }
        = Array.Empty<Part>();
}
