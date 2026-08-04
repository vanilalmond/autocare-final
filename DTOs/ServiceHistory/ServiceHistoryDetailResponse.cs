namespace AutoCare.DTOs.ServiceHistory;

// Purpose:
// Defines the public response contract for the complete service-history details for one completed booking.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class ServiceHistoryDetailResponse : ServiceHistoryEntryResponse
{
    // Optional instructions or concerns entered by the customer.
    public string? CustomerNotes { get; set; }

    public List<ServiceHistoryAdditionalRepairItemResponse>
        ApprovedAdditionalRepairs { get; set; }
        = new List<ServiceHistoryAdditionalRepairItemResponse>();

    // Chronological mechanic updates recorded while the service was being completed.
    public List<ServiceHistoryProgressUpdateResponse> ProgressUpdates { get; set; }
        = new List<ServiceHistoryProgressUpdateResponse>();

    // Invoice details associated with the completed booking, when an invoice exists.
    public ServiceHistoryInvoiceResponse? Invoice { get; set; }

    // Detailed customer feedback associated with the completed service, when available.
    public ServiceHistoryFeedbackResponse? Feedback { get; set; }
}
