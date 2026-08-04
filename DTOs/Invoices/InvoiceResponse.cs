using AutoCare.Models.Enums;

namespace AutoCare.DTOs.Invoices;

// Purpose:
// Defines the public response contract for invoice.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class InvoiceResponse
{
    // Unique identifier of the invoice associated with this operation.
    public Guid InvoiceId { get; set; }

    // Human-readable invoice number shown to customers and administrators.
    public string InvoiceNumber { get; set; } = string.Empty;

    // Unique identifier of the booking associated with this contract.
    public Guid BookingId { get; set; }

    // Human-readable booking reference displayed to users and support staff.
    public string BookingReference { get; set; } = string.Empty;

    // Display name of the customer associated with the record.
    public string CustomerFullName { get; set; } = string.Empty;

    // Email address of the customer who owns the booking.
    public string CustomerEmail { get; set; } = string.Empty;

    // Registration number of the vehicle associated with the booking.
    public string VehicleRegistrationNumber { get; set; } = string.Empty;

    // Display name of the administrator or system actor who issued the record.
    public string IssuedByFullName { get; set; } = string.Empty;

    // Current lifecycle status of the represented record.
    public InvoiceStatus Status { get; set; }

    // ISO-style currency code used for monetary values, such as MYR.
    public string CurrencyCode { get; set; } = string.Empty;

    // Combined line-item value before tax is added.
    public decimal Subtotal { get; set; }

    // Tax amount added to the invoice subtotal.
    public decimal TaxAmount { get; set; }

    // Final monetary total after tax and other included amounts.
    public decimal TotalAmount { get; set; }

    // Provider or administrator reference proving the payment transaction.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? PaymentReference { get; set; }

    // UTC timestamp indicating when the invoice or reminder was issued.
    public DateTimeOffset? IssuedAt { get; set; }

    // UTC timestamp indicating when payment was recorded successfully.
    public DateTimeOffset? PaidAt { get; set; }

    // Optional contextual notes associated with the operation or record.
    public string? Notes { get; set; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }

    // Collection of invoice line items used to explain the total charge.
    public List<InvoiceLineItemResponse> LineItems { get; set; }
        = new List<InvoiceLineItemResponse>();
}
