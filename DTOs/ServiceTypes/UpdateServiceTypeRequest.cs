using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.ServiceTypes;

// Purpose:
// Defines the API request contract used when editing an existing service-catalogue entry.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class UpdateServiceTypeRequest
{
    // Short unique code used to identify a service offering.
    // Validation: The value is required; length must be between 3 and 30 characters.
    [Required]
    [StringLength(30, MinimumLength = 3)]
    public string ServiceCode { get; set; } = string.Empty;

    // Human-readable name of the represented catalogue or service-centre record.
    // Validation: The value is required; length must be between 2 and 120 characters.
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    // Human-readable explanation of the service, item, transaction, or recommendation.
    // Validation: Length cannot exceed 500 characters.
    // This value may be omitted when the related information is unavailable or not applicable.
    [StringLength(500)]
    public string? Description { get; set; }

    // Domain category used to classify the service, part, or notification.
    // Validation: The value is required; the value must be a defined member of the expected enum.
    [Required]
    [EnumDataType(typeof(ServiceCategory))]
    public ServiceCategory Category { get; set; }

    // Expected time required to complete the service, measured in minutes.
    // Validation: The value must remain between 1 and 1440.
    [Range(1, 1440)]
    public int EstimatedDurationMinutes { get; set; }

    // Standard price of the service or catalogue item before taxes or adjustments.
    // Validation: The value must remain between 0 and 999999.99.
    [Range(typeof(decimal), "0", "999999.99")]
    public decimal BasePrice { get; set; }

    // Indicates whether the represented account or catalogue record is available for current
    // operations.
    public bool IsActive { get; set; }
}
