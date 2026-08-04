using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the part domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class Part
{
    // Purpose:
    // Stores the unique identifier for the related part record.
    [Key]
    public Guid PartId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the part number value used by the part contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(50)]
    public string PartNumber { get; set; } = string.Empty;

    // Purpose:
    // Stores the name displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    // Purpose:
    // Stores the category value used by the part contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(80)]
    public string? Category { get; set; }

    // Purpose:
    // Stores the unit price value used by the part contract.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(typeof(decimal), "0", "9999999999.99")]
    public decimal UnitPrice { get; set; }

    // Purpose:
    // Stores the reorder level value used by the part contract.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(0, int.MaxValue)]
    public int ReorderLevel { get; set; }

    // Purpose:
    // Indicates whether is active is true for the current record or page state.
    public bool IsActive { get; set; } = true;

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the service centre inventories value used by the part contract.
    public ICollection<ServiceCentreInventory> ServiceCentreInventories { get; set; }
        = new List<ServiceCentreInventory>();
}
