using AutoCare.Models.Enums;

namespace AutoCare.ViewModels.CustomerCare;

// Purpose:
// Defines the view-model contract used by AutoCare's customer care user interface
// to present or collect information related to customer service history item.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CustomerServiceHistoryItemViewModel
{
    // Purpose:
    // Stores the unique identifier for the related booking record.
    public Guid BookingId { get; init; }

    // Purpose:
    // Carries the booking reference value between the MVC controller and Razor view.
    public string BookingReference { get; init; } = string.Empty;

    // Purpose:
    // Carries the vehicle registration number value between the MVC controller and Razor view.
    public string VehicleRegistrationNumber { get; init; } = string.Empty;

    // Purpose:
    // Stores the appointment at timestamp or date used to track this workflow.
    public DateTimeOffset AppointmentAt { get; init; }

    // Purpose:
    // Stores the completed at timestamp or date used to track this workflow.
    public DateTimeOffset CompletedAt { get; init; }

    // Purpose:
    // Stores the current status value that controls available workflow actions.
    public BookingStatus Status { get; init; }

    // Purpose:
    // Carries the original service total value between the MVC controller and Razor view.
    public decimal OriginalServiceTotal { get; init; }

    // Purpose:
    // Carries the approved repair total value between the MVC controller and Razor view.
    public decimal ApprovedRepairTotal { get; init; }

    // Purpose:
    // Stores the calculated total service amount used for summaries, paging, or financial display.
    public decimal TotalServiceAmount =>
        OriginalServiceTotal + ApprovedRepairTotal;

    // Purpose:
    // Indicates whether has invoice is true for the current record or page state.
    public bool HasInvoice { get; init; }

    // Purpose:
    // Stores the current invoice status value that controls available workflow actions.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public InvoiceStatus? InvoiceStatus { get; init; }

    // Purpose:
    // Indicates whether has feedback is true for the current record or page state.
    public bool HasFeedback { get; init; }

    // Purpose:
    // Carries the feedback rating value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public int? FeedbackRating { get; init; }

    // Purpose:
    // Carries the service names value between the MVC controller and Razor view.
    public IReadOnlyList<string> ServiceNames { get; init; }
        = Array.Empty<string>();
}
