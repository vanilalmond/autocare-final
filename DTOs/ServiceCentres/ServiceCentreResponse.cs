namespace AutoCare.DTOs.ServiceCentres;

// Purpose:
// Defines the public response contract for service centre.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class ServiceCentreResponse
{
    // Unique identifier of the service centre associated with the record.
    public Guid ServiceCentreId { get; set; }

    // Human-readable name of the represented catalogue or service-centre record.
    public string Name { get; set; } = string.Empty;

    // Primary street-address line for the service centre.
    public string AddressLine1 { get; set; } = string.Empty;

    // Optional secondary address information such as unit, building, or district.
    public string? AddressLine2 { get; set; }

    // City in which the service centre is located.
    public string City { get; set; } = string.Empty;

    // State, province, or administrative region of the service-centre address.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? State { get; set; }

    // Postal or ZIP code of the service-centre address.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? PostalCode { get; set; }

    // Country in which the service centre is located.
    public string Country { get; set; } = string.Empty;

    // Primary telephone number for contacting the service centre.
    public string ContactNumber { get; set; } = string.Empty;

    // Email address used for identification, communication, or authentication.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? Email { get; set; }

    // Local time at which the service centre begins normal daily operations.
    public TimeOnly OpeningTime { get; set; }

    // Local time at which the service centre stops accepting normal daily work.
    public TimeOnly ClosingTime { get; set; }

    // Indicates whether the represented account or catalogue record is available for current
    // operations.
    public bool IsActive { get; set; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }

    // UTC timestamp indicating when the represented record was last modified.
    public DateTimeOffset UpdatedAt { get; set; }
}
