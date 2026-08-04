using AutoCare.DTOs.Invoices;
using AutoCare.DTOs.Payments;
using AutoCare.Models;

namespace AutoCare.Services;

// Type overview:
// Maps invoice and payment entities into customer-facing response DTOs.
public static class CustomerInvoicePaymentResponseMapper
{
    // Purpose:
    // Maps internal application data into the to invoice response contract so callers receive
    // only the intended fields.
    //
    // Called by:
    // Controllers or services when internal entities must be converted into public response
    // DTOs.
    //
    // Inputs:
    // - invoice: The invoice value required by this operation.
    //
    // Process:
    // 1. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A InvoiceResponse used by the calling workflow.
    //
    // Expected failure cases:
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public static InvoiceResponse ToInvoiceResponse(Invoice invoice)
    {
        // Step: Map the approved fields into the result contract returned to the caller.
        return new InvoiceResponse
        {
            InvoiceId = invoice.InvoiceId,
            InvoiceNumber = invoice.InvoiceNumber,
            BookingId = invoice.BookingId,
            BookingReference =
                invoice.Booking?.BookingReference ?? string.Empty,
            CustomerFullName =
                invoice.Booking?.CustomerUser?.FullName ?? string.Empty,
            CustomerEmail =
                invoice.Booking?.CustomerUser?.Email ?? string.Empty,
            VehicleRegistrationNumber =
                invoice.Booking?.Vehicle?.RegistrationNumber ?? string.Empty,
            IssuedByFullName =
                invoice.IssuedByUser?.FullName ?? string.Empty,
            Status = invoice.Status,
            CurrencyCode = invoice.CurrencyCode,
            Subtotal = invoice.Subtotal,
            TaxAmount = invoice.TaxAmount,
            TotalAmount = invoice.TotalAmount,
            PaymentReference = invoice.PaymentReference,
            IssuedAt = invoice.IssuedAt,
            PaidAt = invoice.PaidAt,
            Notes = invoice.Notes,
            CreatedAt = invoice.CreatedAt,
            LineItems = invoice.InvoiceLineItems
                .OrderBy(item => item.Description)
                .Select(item => new InvoiceLineItemResponse
                {
                    InvoiceLineItemId = item.InvoiceLineItemId,
                    Description = item.Description,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    LineTotal = item.LineTotal
                })
                .ToList()
        };
    }

    // Purpose:
    // Maps internal application data into the to payment response contract so callers receive
    // only the intended fields.
    //
    // Called by:
    // Controllers or services when internal entities must be converted into public response
    // DTOs.
    //
    // Inputs:
    // - payment: The payment value required by this operation.
    //
    // Process:
    // 1. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A PaymentTransactionResponse used by the calling workflow.
    //
    // Expected failure cases:
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    public static PaymentTransactionResponse ToPaymentResponse(
        PaymentTransaction payment
    )
    {
        // Step: Map the approved fields into the result contract returned to the caller.
        return new PaymentTransactionResponse
        {
            PaymentTransactionId = payment.PaymentTransactionId,
            PaymentAttemptReference = payment.PaymentAttemptReference,
            InvoiceId = payment.InvoiceId,
            InvoiceNumber = payment.Invoice?.InvoiceNumber ?? string.Empty,
            InvoiceTotalAmount =
                payment.Invoice?.TotalAmount ?? payment.Amount,
            PaymentProvider = payment.PaymentProvider,
            ProviderPaymentReference =
                payment.ProviderPaymentReference,
            ProviderOrderReference =
                payment.ProviderOrderReference,
            Amount = payment.Amount,
            CurrencyCode = payment.CurrencyCode,
            Status = payment.Status,
            FailureCode = payment.FailureCode,
            FailureMessage = payment.FailureMessage,
            CompletedAt = payment.CompletedAt,
            FailedAt = payment.FailedAt,
            RefundedAt = payment.RefundedAt,
            CreatedAt = payment.CreatedAt,
            UpdatedAt = payment.UpdatedAt
        };
    }
}
