using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Invoices;

// Purpose:
// Defines the API request contract used when recording external payment information against an invoice.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class MarkInvoicePaidRequest
{
    // Provider or administrator reference proving the payment transaction.
    // Validation: The value is required; length must be between 3 and 100 characters.
    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string PaymentReference { get; set; } = string.Empty;
}
