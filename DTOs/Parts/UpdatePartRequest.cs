using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Parts;

// Purpose:
// Defines the API request contract used when editing an existing part in the master catalogue.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class UpdatePartRequest
{
    // Unique catalogue code used to identify the part.
    // Validation: The value is required; length must be between 1 and 50 characters.
    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string PartNumber { get; set; } = string.Empty;

    // Human-readable name of the represented catalogue or service-centre record.
    // Validation: The value is required; length must be between 2 and 150 characters.
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    // Domain category used to classify the service, part, or notification.
    // Validation: Length cannot exceed 80 characters.
    // This value may be omitted when the related information is unavailable or not applicable.
    [StringLength(80)]
    public string? Category { get; set; }

    // Price charged or recorded for one unit.
    // Validation: The value must remain between 0 and 9999999999.99.
    [Range(typeof(decimal), "0", "9999999999.99")]
    public decimal UnitPrice { get; set; }

    // Available-stock threshold used to identify low inventory.
    // Validation: The value must fall within the configured numeric range.
    [Range(0, int.MaxValue)]
    public int ReorderLevel { get; set; }
}
