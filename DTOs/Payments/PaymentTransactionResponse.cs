using AutoCare.Models.Enums;

namespace AutoCare.DTOs.Payments;

// Purpose:
// Defines the public response contract for a payment attempt and its current provider status.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class PaymentTransactionResponse
{
    // Unique identifier of the payment transaction record.
    public Guid PaymentTransactionId { get; set; }

    // AutoCare reference used to identify this payment attempt.
    public string PaymentAttemptReference { get; set; } = string.Empty;

    // Unique identifier of the invoice associated with this operation.
    public Guid InvoiceId { get; set; }

    // Human-readable invoice number shown to customers and administrators.
    public string InvoiceNumber { get; set; } = string.Empty;

    // Final total amount recorded for the related invoice.
    public decimal InvoiceTotalAmount { get; set; }

    // Payment provider or test mechanism used to process the transaction.
    public string PaymentProvider { get; set; } = string.Empty;

    // Transaction reference assigned by the payment provider.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? ProviderPaymentReference { get; set; }

    // Order reference assigned by the external payment provider.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? ProviderOrderReference { get; set; }

    // Monetary amount associated with the operation.
    public decimal Amount { get; set; }

    // ISO-style currency code used for monetary values, such as MYR.
    public string CurrencyCode { get; set; } = string.Empty;

    // Current lifecycle status of the represented record.
    public PaymentTransactionStatus Status { get; set; }

    // Machine-readable code describing why an operation failed.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? FailureCode { get; set; }

    // User-safe explanation of the failure returned to the client.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? FailureMessage { get; set; }

    // UTC timestamp indicating when the work, reminder, or booking was completed.
    public DateTimeOffset? CompletedAt { get; set; }

    // UTC timestamp indicating when the payment attempt entered a failed state.
    public DateTimeOffset? FailedAt { get; set; }

    // UTC timestamp indicating when the payment was refunded.
    public DateTimeOffset? RefundedAt { get; set; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }

    // UTC timestamp indicating when the represented record was last modified.
    public DateTimeOffset UpdatedAt { get; set; }
}
