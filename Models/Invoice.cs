using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the invoice domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class Invoice
{
    // Purpose:
    // Stores the unique identifier for the related invoice record.
    [Key]
    public Guid InvoiceId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the invoice number value used by the invoice contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(40)]
    public string InvoiceNumber { get; set; } = string.Empty;

    // Purpose:
    // Stores the unique identifier for the related booking record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid BookingId { get; set; }

    // Purpose:
    // Stores the booking value used by the invoice contract.
    public ServiceBooking Booking { get; set; } = null!;

    // Purpose:
    // Stores the unique identifier for the related issued by user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string IssuedByUserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the issued by user value used by the invoice contract.
    public ApplicationUser IssuedByUser { get; set; } = null!;

    // Purpose:
    // Stores the current status value that controls available workflow actions.
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    // Purpose:
    // Stores the currency code value used by the invoice contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(3)]
    public string CurrencyCode { get; set; } = "MYR";

    // Purpose:
    // Stores the subtotal value used by the invoice contract.
    public decimal Subtotal { get; set; }

    // Purpose:
    // Stores the tax amount value used by the invoice contract.
    public decimal TaxAmount { get; set; }

    // Purpose:
    // Stores the calculated total amount used for summaries, paging, or financial display.
    public decimal TotalAmount { get; set; }

    // Purpose:
    // Stores the payment reference value used by the invoice contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(100)]
    public string? PaymentReference { get; set; }

    // Purpose:
    // Stores the issued at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? IssuedAt { get; set; }

    // Purpose:
    // Stores the paid at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? PaidAt { get; set; }

    // Purpose:
    // Stores the notes displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(500)]
    public string? Notes { get; set; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the invoice line items value used by the invoice contract.
    public ICollection<InvoiceLineItem> InvoiceLineItems { get; set; }
        = new List<InvoiceLineItem>();

    // Purpose:
    // Stores the payment transactions value used by the invoice contract.
    public ICollection<PaymentTransaction> PaymentTransactions { get; set; }
        = new List<PaymentTransaction>();
}
