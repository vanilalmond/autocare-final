using AutoCare.Models;

namespace AutoCare.ViewModels.AdminInvoicePayments;

// Purpose:
// Defines the view-model contract used by AutoCare's admin invoice payments user interface
// to present or collect information related to completed bookings for invoice.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CompletedBookingsForInvoiceViewModel
{
    // Purpose:
    // Contains the bookings displayed or processed by the current page or operation.
    public IReadOnlyList<ServiceBooking> Bookings { get; init; }
        = Array.Empty<ServiceBooking>();
}
