using AutoCare.Services;

namespace AutoCare.ViewModels.CustomerInvoices;

// Purpose:
// Defines the view-model contract used by AutoCare's customer invoices user interface
// to present or collect information related to customer invoices list.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CustomerInvoicesListViewModel
{
    // Purpose:
    // Contains the invoices displayed or processed by the current page or operation.
    public IReadOnlyList<CustomerInvoiceSummary> Invoices { get; init; }
        = Array.Empty<CustomerInvoiceSummary>();
}
