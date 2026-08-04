using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the invoice line item domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class InvoiceLineItem
{
    // Purpose:
    // Stores the unique identifier for the related invoice line item record.
    [Key]
    public Guid InvoiceLineItemId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the unique identifier for the related invoice record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid InvoiceId { get; set; }

    // Purpose:
    // Stores the invoice value used by the invoice line item contract.
    public Invoice Invoice { get; set; } = null!;

    // Purpose:
    // Stores the description displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(150)]
    public string Description { get; set; } = string.Empty;

    // Purpose:
    // Stores the quantity value used by the invoice line item contract.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(1, 1000)]
    public int Quantity { get; set; } = 1;

    // Purpose:
    // Stores the unit price value used by the invoice line item contract.
    public decimal UnitPrice { get; set; }

    // Purpose:
    // Stores the line total value used by the invoice line item contract.
    public decimal LineTotal { get; set; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
