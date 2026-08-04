namespace AutoCare.DTOs.RepairRecommendations;

// Purpose:
// Defines the public response contract for part availability at the selected service centre.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class AvailableServiceCentrePartResponse
{
    // Unique identifier of the part in the master parts catalogue.
    public Guid PartId { get; set; }

    // Unique catalogue code used to identify the part.
    public string PartNumber { get; set; } = string.Empty;

    // Human-readable name of the part.
    public string PartName { get; set; } = string.Empty;

    // Domain category used to classify the service, part, or notification.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? Category { get; set; }

    // Price charged or recorded for one unit.
    public decimal UnitPrice { get; set; }

    // Physical quantity currently recorded at the service centre.
    public int QuantityInStock { get; set; }

    // Quantity currently reserved and unavailable for unrelated work.
    public int ReservedQuantity { get; set; }

    // Stock quantity currently available after subtracting reserved units.
    public int AvailableQuantity { get; set; }
}
