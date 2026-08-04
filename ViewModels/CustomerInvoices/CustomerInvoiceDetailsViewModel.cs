using AutoCare.Services;

namespace AutoCare.ViewModels.CustomerInvoices;

// Purpose:
// Defines the view-model contract used by AutoCare's customer invoices user interface
// to present or collect information related to customer invoice details.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CustomerInvoiceDetailsViewModel
{
    // Purpose:
    // Carries the invoice summary value between the MVC controller and Razor view.
    public CustomerInvoiceSummary InvoiceSummary { get; init; } = null!;
}
