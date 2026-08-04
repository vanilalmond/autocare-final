using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Invoices;

// Purpose:
// Defines the API request contract used when submitting data for create invoice.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class CreateInvoiceRequest
{
    // ISO-style currency code used for monetary values, such as MYR.
    // Validation: The value is required; length must be between 3 and 3 characters.
    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string CurrencyCode { get; set; } = "MYR";

    // Tax amount added to the invoice subtotal.
    // Validation: The value must remain between 0 and 999999.99.
    [Range(typeof(decimal), "0", "999999.99")]
    public decimal TaxAmount { get; set; }

    // Optional contextual notes associated with the operation or record.
    // Validation: Length cannot exceed 500 characters.
    [StringLength(500)]
    public string? Notes { get; set; }
}
