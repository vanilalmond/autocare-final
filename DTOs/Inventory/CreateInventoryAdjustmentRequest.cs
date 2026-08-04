using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Inventory;

// Purpose:
// Defines the API request contract used when applying a manual increase or decrease to physical stock.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class CreateInventoryAdjustmentRequest
{
    // Positive increases physical stock; negative decreases it.
    // Zero is rejected by the API.
    // Signed stock movement applied by the inventory transaction.
    public int QuantityChange { get; set; }

    // Optional contextual notes associated with the operation or record.
    // Validation: Length cannot exceed 500 characters.
    [StringLength(500)]
    public string? Notes { get; set; }
}
