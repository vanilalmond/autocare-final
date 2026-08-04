using AutoCare.Services;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.CustomerInvoices;

// Purpose:
// Defines the view-model contract used by AutoCare's customer invoices user interface
// to present or collect information related to create customer payment attempt.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CreateCustomerPaymentAttemptViewModel
{
    // Purpose:
    // Stores the unique identifier for the related invoice record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid InvoiceId { get; set; }

    // Purpose:
    // Carries the idempotency key value between the MVC controller and Razor view.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string IdempotencyKey { get; set; } = string.Empty;

    // Purpose:
    // Carries the invoice summary value between the MVC controller and Razor view.
    [BindNever]
    [ValidateNever]
    public CustomerInvoiceSummary InvoiceSummary { get; set; } = null!;
}
