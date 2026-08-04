namespace AutoCare.DTOs.Bookings;

// Purpose:
// Defines the public response contract for booking service item.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class BookingServiceItemResponse
{
    // Unique identifier of a service item attached to a booking.
    public Guid BookingServiceItemId { get; set; }

    // Unique identifier of a service-catalogue entry.
    public Guid ServiceTypeId { get; set; }

    // Short unique code used to identify a service offering.
    public string ServiceCode { get; set; } = string.Empty;

    // Human-readable name of the booked service.
    public string ServiceName { get; set; } = string.Empty;

    // Standard price of the service or catalogue item before taxes or adjustments.
    public decimal BasePrice { get; set; }

    // Expected time required to complete the service, measured in minutes.
    public int EstimatedDurationMinutes { get; set; }
}
