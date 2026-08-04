using AutoCare.Models;

namespace AutoCare.ViewModels.CustomerCare;

// Purpose:
// Defines the view-model contract used by AutoCare's customer care user interface
// to present or collect information related to customer service history details.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CustomerServiceHistoryDetailsViewModel
{
    // Purpose:
    // Carries the booking value between the MVC controller and Razor view.
    public ServiceBooking Booking { get; init; } = null!;

    // Purpose:
    // Stores the completed at timestamp or date used to track this workflow.
    public DateTimeOffset CompletedAt { get; init; }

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
}
