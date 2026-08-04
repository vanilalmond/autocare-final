using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoCare.Models;

// Purpose:
// Represents the service centre inventory domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class ServiceCentreInventory
{
    // Purpose:
    // Stores the unique identifier for the related service centre inventory record.
    [Key]
    public Guid ServiceCentreInventoryId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the unique identifier for the related service centre record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid ServiceCentreId { get; set; }

    // Purpose:
    // Stores the service centre value used by the service centre inventory contract.
    public ServiceCentre ServiceCentre { get; set; } = null!;

    // Purpose:
    // Stores the unique identifier for the related part record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid PartId { get; set; }

    // Purpose:
    // Stores the part value used by the service centre inventory contract.
    public Part Part { get; set; } = null!;

    // Purpose:
    // Stores the quantity in stock value used by the service centre inventory contract.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(0, int.MaxValue)]
    public int QuantityInStock { get; set; }

    // Purpose:
    // Stores the reserved quantity value used by the service centre inventory contract.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(0, int.MaxValue)]
    public int ReservedQuantity { get; set; }

    // Purpose:
    // Stores the available quantity value used by the service centre inventory contract.
    [NotMapped]
    public int AvailableQuantity =>
        Math.Max(0, QuantityInStock - ReservedQuantity);

    // Purpose:
    // Indicates whether is low stock is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    [NotMapped]
    public bool IsLowStock =>
        Part is not null &&
        AvailableQuantity <= Part.ReorderLevel;

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the transactions value used by the service centre inventory contract.
    public ICollection<InventoryTransaction> Transactions { get; set; }
        = new List<InventoryTransaction>();

    // Purpose:
    // Stores the part reservations value used by the service centre inventory contract.
    public ICollection<AdditionalRepairPartReservation> PartReservations { get; set; }
        = new List<AdditionalRepairPartReservation>();
}
