using AutoCare.Models;

namespace AutoCare.ViewModels.AdminInvoicePayments;

// Purpose:
// Defines the view-model contract used by AutoCare's admin invoice payments user interface
// to present or collect information related to admin payment details.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class AdminPaymentDetailsViewModel
{
    // Purpose:
    // Carries the payment value between the MVC controller and Razor view.
    public PaymentTransaction Payment { get; init; } = null!;
}
