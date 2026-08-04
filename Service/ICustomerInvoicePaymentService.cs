using AutoCare.Models;
using AutoCare.Models.Enums;

namespace AutoCare.Services;

// Type overview:
// Provides stable named values used to communicate application state or business failures.
// Callers use these values to translate expected outcomes into controlled user or API responses.
public enum CustomerInvoicePaymentFailure
{
    // No failure occurred; the operation completed successfully.
    None,
    // The required invoice record could not be found.
    InvoiceNotFound,
    // The required payment record could not be found.
    PaymentNotFound,
    // The idempotency key value was not supplied but is required for this operation.
    IdempotencyKeyRequired,
    // Represents the expected failure condition: idempotency key already used.
    IdempotencyKeyAlreadyUsed,
    // Represents the expected failure condition: invoice not payable.
    InvoiceNotPayable,
    // Represents the expected failure condition: pending payment attempt exists.
    PendingPaymentAttemptExists,
    // A payment attempt conflict prevents the requested operation.
    PaymentAttemptConflict
}

// Type overview:
// Groups application data or behavior used by the AutoCare service layer.
public sealed class CustomerInvoiceSummary
{
    // Contains the invoice value used or returned by this service-layer type.
    public Invoice Invoice { get; init; } = null!;

    // Contains the latest payment value used or returned by this service-layer type.
    public PaymentTransaction? LatestPayment { get; init; }
}

// Type overview:
// Carries one page of customer payments records together with pagination metadata.
public sealed class CustomerPaymentsPage
{
    // Contains the records included in the current page.
    public IReadOnlyList<PaymentTransaction> Items { get; init; }
        = Array.Empty<PaymentTransaction>();

    // Contains the one-based page number represented by this result.
    public int PageNumber { get; init; }

    // Contains the maximum number of records requested for this page.
    public int PageSize { get; init; }

    // Contains the total number of matching records before pagination is applied.
    public int TotalCount { get; init; }
}

// Type overview:
// Represents the outcome of the customer payment attempt workflow without using exceptions
// for expected business failures.
public sealed class CustomerPaymentAttemptResult
{
    // Contains the payment value used or returned by this service-layer type.
    public PaymentTransaction? Payment { get; private init; }

    // Contains the stable business failure code when the operation did not succeed.
    public CustomerInvoicePaymentFailure Failure { get; private init; }

    // Indicates whether the current access context or result satisfies the is existing attempt condition.
    public bool IsExistingAttempt { get; private init; }

    // Indicates whether the operation completed successfully and a usable result value is available.
    public bool Succeeded =>
        Failure == CustomerInvoicePaymentFailure.None &&
        Payment is not null;

    // Purpose:
    // Creates a successful operation result containing the completed workflow value and a
    // no-failure status.
    //
    // Called by:
    // Other service methods that need to construct a consistent CustomerPaymentAttemptResult
    // outcome.
    //
    // Inputs:
    // - payment: The payment value required by this operation.
    // - isExistingAttempt: The Boolean value that controls or filters the is existing attempt
    // state.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A CustomerPaymentAttemptResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static CustomerPaymentAttemptResult Success(
        PaymentTransaction payment,
        bool isExistingAttempt = false
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new CustomerPaymentAttemptResult
        {
            Payment = payment,
            IsExistingAttempt = isExistingAttempt,
            Failure = CustomerInvoicePaymentFailure.None
        };
    }

    // Purpose:
    // Creates a failed operation result containing the supplied stable business failure code
    // and no successful value.
    //
    // Called by:
    // Other service methods that need to construct a consistent CustomerPaymentAttemptResult
    // outcome.
    //
    // Inputs:
    // - failure: The stable service-layer failure value to place in the operation result.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A CustomerPaymentAttemptResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static CustomerPaymentAttemptResult Failed(
        CustomerInvoicePaymentFailure failure
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new CustomerPaymentAttemptResult
        {
            Failure = failure
        };
    }
}

// Type overview:
// Defines the customer invoice and payment-access contract.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface ICustomerInvoicePaymentService
{
    // Purpose:
    // Retrieves invoice summaries belonging to the authenticated customer.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // ICustomerInvoicePaymentService contract; normally implemented by
    // CustomerInvoicePaymentService.
    //
    // Inputs:
    // - customerUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous IReadOnlyList<CustomerInvoiceSummary> value used by the calling
    // controller, background task, or service.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<IReadOnlyList<CustomerInvoiceSummary>> GetMyInvoicesAsync(
        string customerUserId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves one invoice with booking, vehicle, service, item, and payment details after
    // enforcing customer ownership.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // ICustomerInvoicePaymentService contract; normally implemented by
    // CustomerInvoicePaymentService.
    //
    // Inputs:
    // - customerUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - invoiceId: The unique identifier of the invoice record involved in the operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous CustomerInvoiceSummary? value used by the calling controller,
    // background task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<CustomerInvoiceSummary?> GetInvoiceAsync(
        string customerUserId,
        Guid invoiceId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves a filtered and paginated list of payment attempts belonging to the
    // authenticated customer.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // ICustomerInvoicePaymentService contract; normally implemented by
    // CustomerInvoicePaymentService.
    //
    // Inputs:
    // - customerUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - status: An optional status filter or the requested workflow status.
    // - pageNumber: A pagination value controlling which records are returned and how many
    // records appear in the page.
    // - pageSize: A pagination value controlling which records are returned and how many
    // records appear in the page.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous CustomerPaymentsPage value used by the calling controller, background
    // task, or service.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<CustomerPaymentsPage> GetMyPaymentsAsync(
        string customerUserId,
        PaymentTransactionStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves one payment attempt and its related invoice after enforcing customer
    // ownership.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // ICustomerInvoicePaymentService contract; normally implemented by
    // CustomerInvoicePaymentService.
    //
    // Inputs:
    // - customerUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - paymentTransactionId: The unique identifier of the payment transaction record
    // involved in the operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous PaymentTransaction? value used by the calling controller, background
    // task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<PaymentTransaction?> GetPaymentAsync(
        string customerUserId,
        Guid paymentTransactionId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Creates a payment-attempt record for an eligible unpaid invoice after validating
    // ownership, amount, provider, and reference data.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // ICustomerInvoicePaymentService contract; normally implemented by
    // CustomerInvoicePaymentService.
    //
    // Inputs:
    // - customerUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - invoiceId: The unique identifier of the invoice record involved in the operation.
    // - idempotencyKey: The idempotency key value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<CustomerPaymentAttemptResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<CustomerPaymentAttemptResult> CreatePaymentAttemptAsync(
        string customerUserId,
        Guid invoiceId,
        string? idempotencyKey,
        CancellationToken cancellationToken = default
    );
}
