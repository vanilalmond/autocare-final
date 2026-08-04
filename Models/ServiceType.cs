using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the service type domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class ServiceType
{
    // Purpose:
    // Stores the unique identifier for the related service type record.
    [Key]
    public Guid ServiceTypeId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the service code value used by the service type contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(30)]
    public string ServiceCode { get; set; } = string.Empty;

    // Purpose:
    // Stores the name displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    // Purpose:
    // Stores the description displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(500)]
    public string? Description { get; set; }

    // Purpose:
    // Stores the category value used by the service type contract.
    public ServiceCategory Category { get; set; }

    // Purpose:
    // Stores the estimated duration minutes value used by the service type contract.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(1, 1440)]
    public int EstimatedDurationMinutes { get; set; }

    // Purpose:
    // Stores the base price value used by the service type contract.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(typeof(decimal), "0", "999999.99")]
    public decimal BasePrice { get; set; }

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
    // Stores the booking service items value used by the service type contract.
    public ICollection<BookingServiceItem> BookingServiceItems { get; set; }
        = new List<BookingServiceItem>();
}
