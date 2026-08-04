using AutoCare.Models.Enums;

namespace AutoCare.DTOs.ServiceHistory;

// Purpose:
// Defines the public response contract for one invoice line shown in service history.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class ServiceHistoryInvoiceLineItemResponse
{
    // Unique identifier of an individual invoice line item.
    public Guid InvoiceLineItemId { get; set; }

    // Human-readable explanation of the service, item, transaction, or recommendation.
    public string Description { get; set; } = string.Empty;

    // Number of units requested, recommended, invoiced, or transacted.
    public int Quantity { get; set; }

    // Price charged or recorded for one unit.
    public decimal UnitPrice { get; set; }

    // Calculated charge for the line after multiplying quantity by unit price.
    public decimal LineTotal { get; set; }
}

// Purpose:
// Defines the public response contract for invoice and payment details shown in service history.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class ServiceHistoryInvoiceResponse
{
    // Unique identifier of the invoice associated with this operation.
    public Guid InvoiceId { get; set; }

    // Human-readable invoice number shown to customers and administrators.
    public string InvoiceNumber { get; set; } = string.Empty;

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

    // Collection of invoice line items used to explain the total charge.
    public List<ServiceHistoryInvoiceLineItemResponse> LineItems { get; set; }
        = new List<ServiceHistoryInvoiceLineItemResponse>();
}
