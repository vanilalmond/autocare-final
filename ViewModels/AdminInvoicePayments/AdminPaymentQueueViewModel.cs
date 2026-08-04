using AutoCare.Models;
using AutoCare.Models.Enums;

namespace AutoCare.ViewModels.AdminInvoicePayments;

// Purpose:
// Defines the view-model contract used by AutoCare's admin invoice payments user interface
// to present or collect information related to admin payment queue.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class AdminPaymentQueueViewModel
{
    // Purpose:
    // Contains the payments displayed or processed by the current page or operation.
    public IReadOnlyList<PaymentTransaction> Payments { get; init; }
        = Array.Empty<PaymentTransaction>();

    // Purpose:
    // Stores the current selected status value that controls available workflow actions.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public PaymentTransactionStatus? SelectedStatus { get; init; }

    // Purpose:
    // Carries the page number value between the MVC controller and Razor view.
    public int PageNumber { get; init; }

    // Purpose:
    // Carries the page size value between the MVC controller and Razor view.
    public int PageSize { get; init; }

    // Purpose:
    // Stores the calculated total count used for summaries, paging, or financial display.
    public int TotalCount { get; init; }

    // Purpose:
    // Stores the calculated total pages used for summaries, paging, or financial display.
    public int TotalPages =>
        TotalCount == 0
            ? 1
            : (int)Math.Ceiling((double)TotalCount / PageSize);
}
