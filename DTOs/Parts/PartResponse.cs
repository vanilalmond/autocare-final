namespace AutoCare.DTOs.Parts;

// Purpose:
// Defines the public response contract for part.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class PartResponse
{
    // Unique identifier of the part in the master parts catalogue.
    public Guid PartId { get; set; }

    // Unique catalogue code used to identify the part.
    public string PartNumber { get; set; } = string.Empty;

    // Human-readable name of the represented catalogue or service-centre record.
    public string Name { get; set; } = string.Empty;

    // Domain category used to classify the service, part, or notification.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? Category { get; set; }

    // Price charged or recorded for one unit.
    public decimal UnitPrice { get; set; }

    // Available-stock threshold used to identify low inventory.
    public int ReorderLevel { get; set; }

    // Indicates whether the represented account or catalogue record is available for current
    // operations.
    public bool IsActive { get; set; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }

    // UTC timestamp indicating when the represented record was last modified.
    public DateTimeOffset UpdatedAt { get; set; }
}
