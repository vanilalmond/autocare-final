using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.ServiceCentres;

// Purpose:
// Defines the API request contract used when editing the details and operating hours of a service centre.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class UpdateServiceCentreRequest
{
    // Human-readable name of the represented catalogue or service-centre record.
    // Validation: The value is required; length must be between 2 and 120 characters.
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    // Primary street-address line for the service centre.
    // Validation: The value is required; length must be between 2 and 150 characters.
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string AddressLine1 { get; set; } = string.Empty;

    // Optional secondary address information such as unit, building, or district.
    // Validation: Length cannot exceed 150 characters.
    [StringLength(150)]
    public string? AddressLine2 { get; set; }

    // City in which the service centre is located.
    // Validation: The value is required; length must be between 2 and 80 characters.
    [Required]
    [StringLength(80, MinimumLength = 2)]
    public string City { get; set; } = string.Empty;

    // State, province, or administrative region of the service-centre address.
    // Validation: Length cannot exceed 80 characters.
    // This value may be omitted when the related information is unavailable or not applicable.
    [StringLength(80)]
    public string? State { get; set; }

    // Postal or ZIP code of the service-centre address.
    // Validation: Length cannot exceed 20 characters.
    // This value may be omitted when the related information is unavailable or not applicable.
    [StringLength(20)]
    public string? PostalCode { get; set; }

    // Country in which the service centre is located.
    // Validation: The value is required; length must be between 2 and 80 characters.
    [Required]
    [StringLength(80, MinimumLength = 2)]
    public string Country { get; set; } = "Malaysia";

    // Primary telephone number for contacting the service centre.
    // Validation: The value is required; length must be between 3 and 30 characters.
    [Required]
    [StringLength(30, MinimumLength = 3)]
    public string ContactNumber { get; set; } = string.Empty;

    // Email address used for identification, communication, or authentication.
    // Validation: Length cannot exceed 256 characters; the value must have a valid email-address format.
    // This value may be omitted when the related information is unavailable or not applicable.
    [EmailAddress]
    [StringLength(256)]
    public string? Email { get; set; }

    // Local time at which the service centre begins normal daily operations.
    // Validation: The value is required.
    // This value may be omitted when the related information is unavailable or not applicable.
    [Required]
    public TimeOnly? OpeningTime { get; set; }

    // Local time at which the service centre stops accepting normal daily work.
    // Validation: The value is required.
    // This value may be omitted when the related information is unavailable or not applicable.
    [Required]
    public TimeOnly? ClosingTime { get; set; }
}
