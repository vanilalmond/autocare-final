namespace AutoCare.DTOs.Inventory;

// Purpose:
// Defines the public response contract for a part stocked at a specific service centre.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class ServiceCentreInventoryResponse
{
    // Unique identifier of the part record at a specific service centre.
    public Guid ServiceCentreInventoryId { get; set; }

    // Unique identifier of the service centre associated with the record.
    public Guid ServiceCentreId { get; set; }

    // Display name of the selected service centre.
    public string ServiceCentreName { get; set; } = string.Empty;

    // Unique identifier of the part in the master parts catalogue.
    public Guid PartId { get; set; }

    // Unique catalogue code used to identify the part.
    public string PartNumber { get; set; } = string.Empty;

    // Human-readable name of the part.
    public string PartName { get; set; } = string.Empty;

    // Category assigned to the inventory part.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? PartCategory { get; set; }

    // Price charged or recorded for one unit.
    public decimal UnitPrice { get; set; }

    // Available-stock threshold used to identify low inventory.
    public int ReorderLevel { get; set; }

    // Indicates whether the underlying catalogue part is currently active.
    public bool PartIsActive { get; set; }

    // Physical quantity currently recorded at the service centre.
    public int QuantityInStock { get; set; }

    // Quantity currently reserved and unavailable for unrelated work.
    public int ReservedQuantity { get; set; }

    // Stock quantity currently available after subtracting reserved units.
    public int AvailableQuantity { get; set; }

    // Indicates whether available stock is at or below the configured reorder level.
    public bool IsLowStock { get; set; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }

    // UTC timestamp indicating when the represented record was last modified.
    public DateTimeOffset UpdatedAt { get; set; }
}
