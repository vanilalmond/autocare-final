using AutoCare.Models.Enums;

namespace AutoCare.DTOs.ServiceHistory;

// Purpose:
// Defines the public response contract for a summarized completed-service history entry.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class ServiceHistoryEntryResponse
{
    // Unique identifier of the booking associated with this contract.
    public Guid BookingId { get; set; }

    // Human-readable booking reference displayed to users and support staff.
    public string BookingReference { get; set; } = string.Empty;

    // Registration number of the vehicle associated with the booking.
    public string VehicleRegistrationNumber { get; set; } = string.Empty;

    // Effective appointment timestamp used for the completed service-history entry.
    public DateTimeOffset AppointmentAt { get; set; }

    // UTC timestamp indicating when the work, reminder, or booking was completed.
    public DateTimeOffset CompletedAt { get; set; }

    // Current lifecycle status of the booking represented in service history.
    public BookingStatus BookingStatus { get; set; }

    // Combined value of the services included in the original booking.
    public decimal OriginalServiceTotal { get; set; }

    // Combined estimated value of additional repairs approved by the customer.
    public decimal ApprovedRepairTotal { get; set; }

    // Combined value of original services and approved additional repairs.
    public decimal TotalServiceAmount { get; set; }

    // Indicates whether an invoice exists for the completed booking.
    public bool HasInvoice { get; set; }

    // Current payment lifecycle status of the related invoice.
    // This value may be omitted when the related information is unavailable or not applicable.
    public InvoiceStatus? InvoiceStatus { get; set; }

    // Indicates whether feedback has been submitted for the completed booking.
    public bool HasFeedback { get; set; }

    // Numeric rating submitted for the completed service, when feedback exists.
    public int? FeedbackRating { get; set; }

    // Services included in the booking or service-history entry.
    public List<ServiceHistoryServiceItemResponse> Services { get; set; }
        = new List<ServiceHistoryServiceItemResponse>();
}
