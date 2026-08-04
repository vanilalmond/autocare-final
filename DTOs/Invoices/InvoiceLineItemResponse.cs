namespace AutoCare.DTOs.Invoices;

// Purpose:
// Defines the public response contract for invoice line item.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class InvoiceLineItemResponse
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
