using AutoCare.Models.Enums;

namespace AutoCare.DTOs.ServiceTypes;

// Purpose:
// Defines the public response contract for service type.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class ServiceTypeResponse
{
    // Unique identifier of a service-catalogue entry.
    public Guid ServiceTypeId { get; set; }

    // Short unique code used to identify a service offering.
    public string ServiceCode { get; set; } = string.Empty;

    // Human-readable name of the represented catalogue or service-centre record.
    public string Name { get; set; } = string.Empty;

    // Human-readable explanation of the service, item, transaction, or recommendation.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? Description { get; set; }

    // Domain category used to classify the service, part, or notification.
    public ServiceCategory Category { get; set; }

    // Expected time required to complete the service, measured in minutes.
    public int EstimatedDurationMinutes { get; set; }

    // Standard price of the service or catalogue item before taxes or adjustments.
    public decimal BasePrice { get; set; }

    // Indicates whether the represented account or catalogue record is available for current
    // operations.
    public bool IsActive { get; set; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }
}
