using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the payment transaction domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class PaymentTransaction
{
    // Purpose:
    // Stores the unique identifier for the related payment transaction record.
    [Key]
    public Guid PaymentTransactionId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the payment attempt reference value used by the payment transaction contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(50)]
    public string PaymentAttemptReference { get; set; } = string.Empty;

    // Purpose:
    // Stores the unique identifier for the related invoice record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid InvoiceId { get; set; }

    // Purpose:
    // Stores the invoice value used by the payment transaction contract.
    public Invoice Invoice { get; set; } = null!;

    // Purpose:
    // Stores the unique identifier for the related initiated by user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string InitiatedByUserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the initiated by user value used by the payment transaction contract.
    public ApplicationUser InitiatedByUser { get; set; } = null!;

    // Provider-neutral identifier such as TEST_MANUAL, RAZORPAY, or STRIPE.
    // No card, bank-account, or wallet details are stored here.
    // Purpose:
    // Stores the payment provider value used by the payment transaction contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(50)]
    public string PaymentProvider { get; set; } = "TEST_MANUAL";

    // Purpose:
    // Stores the provider payment reference value used by the payment transaction contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(120)]
    public string? ProviderPaymentReference { get; set; }

    // Purpose:
    // Stores the provider order reference value used by the payment transaction contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(120)]
    public string? ProviderOrderReference { get; set; }

    // Used by the API layer to prevent duplicate payment attempts from retries.
    // Purpose:
    // Stores the idempotency key value used by the payment transaction contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(100)]
    public string IdempotencyKey { get; set; } = string.Empty;

    // Purpose:
    // Stores the amount value used by the payment transaction contract.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(typeof(decimal), "0.01", "9999999999.99")]
    public decimal Amount { get; set; }

    // Purpose:
    // Stores the currency code value used by the payment transaction contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(3)]
    public string CurrencyCode { get; set; } = "MYR";

    // Purpose:
    // Stores the current status value that controls available workflow actions.
    public PaymentTransactionStatus Status { get; set; }
        = PaymentTransactionStatus.Pending;

    // Purpose:
    // Stores the failure code value used by the payment transaction contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(100)]
    public string? FailureCode { get; set; }

    // Purpose:
    // Stores the failure message value used by the payment transaction contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(500)]
    public string? FailureMessage { get; set; }

    // Purpose:
    // Stores the completed at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? CompletedAt { get; set; }

    // Purpose:
    // Stores the failed at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? FailedAt { get; set; }

    // Purpose:
    // Stores the refunded at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? RefundedAt { get; set; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
