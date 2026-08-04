using AutoCare.Data;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data;

namespace AutoCare.Services;

// Type overview:
// Implements customer-scoped invoice and payment retrieval and creates payment-attempt
// records for eligible invoices.
public class CustomerInvoicePaymentService
    : ICustomerInvoicePaymentService
{
    private const string TestManualProvider = "TEST_MANUAL";

    private readonly ApplicationDbContext _context;

    // Purpose:
    // Initializes CustomerInvoicePaymentService and retains the injected dependencies
    // required to perform its work. Implements customer-scoped invoice and payment retrieval
    // and creates payment-attempt records for eligible invoices.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates CustomerInvoicePaymentService.
    //
    // Inputs:
    // - context: The Entity Framework Core database context used for AutoCare queries and
    // persistence.
    //
    // Process:
    // 1. Stores dependencies supplied by ASP.NET Core dependency injection so later
    // operations can reuse the configured database, Identity, notification, email, logging,
    // or storage components.
    //
    // Returns:
    // - A fully initialized CustomerInvoicePaymentService instance ready to execute service
    // operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public CustomerInvoicePaymentService(ApplicationDbContext context)
    {
        // Step: Retain the injected context dependency so later operations can reuse the
        // configured component.
        _context = context;
    }

    // Purpose:
    // Retrieves invoice summaries belonging to the authenticated customer.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the ICustomerInvoicePaymentService abstraction.
    //
    // Inputs:
    // - customerUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous IReadOnlyList<CustomerInvoiceSummary> value used by the calling
    // controller, background task, or service.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<IReadOnlyList<CustomerInvoiceSummary>>
        GetMyInvoicesAsync(
            string customerUserId,
            CancellationToken cancellationToken = default
        )
    {
        EnsureCustomerUserId(customerUserId);

        var invoices = await InvoiceDetailsQuery()
            .Where(invoice =>
                invoice.Booking.CustomerUserId == customerUserId
            )
            .OrderByDescending(invoice => invoice.CreatedAt)
            .ToListAsync(cancellationToken);

        return invoices
            .Select(ToSummary)
            .ToList();
    }

    // Purpose:
    // Retrieves one invoice with booking, vehicle, service, item, and payment details after
    // enforcing customer ownership.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the ICustomerInvoicePaymentService abstraction.
    //
    // Inputs:
    // - customerUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - invoiceId: The unique identifier of the invoice record involved in the operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous CustomerInvoiceSummary? value used by the calling controller,
    // background task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    public async Task<CustomerInvoiceSummary?> GetInvoiceAsync(
        string customerUserId,
        Guid invoiceId,
        CancellationToken cancellationToken = default
    )
    {
        EnsureCustomerUserId(customerUserId);

        var invoice = await InvoiceDetailsQuery()
            .FirstOrDefaultAsync(invoice =>
                invoice.InvoiceId == invoiceId &&
                invoice.Booking.CustomerUserId == customerUserId,
                cancellationToken
            );

        return invoice is null
            ? null
            : ToSummary(invoice);
    }

    // Purpose:
    // Retrieves a filtered and paginated list of payment attempts belonging to the
    // authenticated customer.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the ICustomerInvoicePaymentService abstraction.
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
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous CustomerPaymentsPage value used by the calling controller, background
    // task, or service.
    //
    // Expected failure cases:
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    public async Task<CustomerPaymentsPage> GetMyPaymentsAsync(
        string customerUserId,
        PaymentTransactionStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default
    )
    {
        EnsureCustomerUserId(customerUserId);

        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = PaymentDetailsQuery()
            .Where(payment =>
                payment.InitiatedByUserId == customerUserId
            );

        if (status.HasValue)
        {
            query = query.Where(payment =>
                payment.Status == status.Value
            );
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var payments = await query
            .OrderByDescending(payment => payment.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        // Step: Map the approved fields into the result contract returned to the caller.
        return new CustomerPaymentsPage
        {
            Items = payments,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    // Purpose:
    // Retrieves one payment attempt and its related invoice after enforcing customer
    // ownership.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the ICustomerInvoicePaymentService abstraction.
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
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous PaymentTransaction? value used by the calling controller, background
    // task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<PaymentTransaction?> GetPaymentAsync(
        string customerUserId,
        Guid paymentTransactionId,
        CancellationToken cancellationToken = default
    )
    {
        EnsureCustomerUserId(customerUserId);

        return await PaymentDetailsQuery()
            .FirstOrDefaultAsync(payment =>
                payment.PaymentTransactionId == paymentTransactionId &&
                payment.InitiatedByUserId == customerUserId,
                cancellationToken
            );
    }

    // Purpose:
    // Creates a payment-attempt record for an eligible unpaid invoice after validating
    // ownership, amount, provider, and reference data.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the ICustomerInvoicePaymentService abstraction.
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
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 4. Starts a database transaction when several related changes must either all succeed
    // or all roll back.
    // 5. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 6. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 7. Commits the transaction only after all related database operations complete
    // successfully.
    // 8. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<CustomerPaymentAttemptResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    public async Task<CustomerPaymentAttemptResult>
        CreatePaymentAttemptAsync(
            string customerUserId,
            Guid invoiceId,
            string? idempotencyKey,
            CancellationToken cancellationToken = default
        )
    {
        EnsureCustomerUserId(customerUserId);

        var normalizedIdempotencyKey =
            NormalizeRequiredValue(idempotencyKey);

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (normalizedIdempotencyKey is null ||
            normalizedIdempotencyKey.Length < 8 ||
            normalizedIdempotencyKey.Length > 100)
        {
            // Step: Begin a database transaction so all related state changes succeed or roll
            // back together.
            return CustomerPaymentAttemptResult.Failed(
                // Step: Begin a database transaction so all related state changes succeed or
                // roll back together.
                CustomerInvoicePaymentFailure.IdempotencyKeyRequired
            );
        }

        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        await using var transaction = await _context.Database
            .BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken
            );

        try
        {
            var existingPayment = await PaymentDetailsQuery()
                .FirstOrDefaultAsync(payment =>
                    payment.IdempotencyKey == normalizedIdempotencyKey,
                    cancellationToken
                );

            if (existingPayment is not null)
            {
                // Step: Enforce ownership, role, or assignment boundaries before exposing or
                // changing protected data.
                if (existingPayment.InvoiceId == invoiceId &&
                    existingPayment.InitiatedByUserId == customerUserId)
                {
                    // Step: Return a stable service outcome that the caller can translate
                    // without depending on exception text.
                    return CustomerPaymentAttemptResult.Success(
                        existingPayment,
                        isExistingAttempt: true
                    );
                }

                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return CustomerPaymentAttemptResult.Failed(
                    CustomerInvoicePaymentFailure
                        .IdempotencyKeyAlreadyUsed
                );
            }

            // Step: Query the required database records using the ownership, status, and
            // relationship filters defined by this workflow.
            var invoice = await _context.Invoices
                .Include(existingInvoice => existingInvoice.Booking)
                .FirstOrDefaultAsync(existingInvoice =>
                    existingInvoice.InvoiceId == invoiceId &&
                    existingInvoice.Booking.CustomerUserId == customerUserId,
                    cancellationToken
                );

            // Step: Stop the workflow when a required record or value is unavailable within
            // the permitted scope.
            if (invoice is null)
            {
                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return CustomerPaymentAttemptResult.Failed(
                    CustomerInvoicePaymentFailure.InvoiceNotFound
                );
            }

            // Step: Enforce the allowed workflow state before applying the requested
            // transition.
            if (invoice.Status != InvoiceStatus.Issued)
            {
                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return CustomerPaymentAttemptResult.Failed(
                    CustomerInvoicePaymentFailure.InvoiceNotPayable
                );
            }

            // Step: Query the required database records using the ownership, status, and
            // relationship filters defined by this workflow.
            var pendingPaymentExists = await _context.PaymentTransactions
                .AsNoTracking()
                .AnyAsync(payment =>
                    payment.InvoiceId == invoiceId &&
                    payment.Status == PaymentTransactionStatus.Pending,
                    cancellationToken
                );

            // Step: Prevent a duplicate record or conflicting assignment before creating or
            // updating application data.
            if (pendingPaymentExists)
            {
                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return CustomerPaymentAttemptResult.Failed(
                    CustomerInvoicePaymentFailure
                        .PendingPaymentAttemptExists
                );
            }

            var payment = new PaymentTransaction
            {
                PaymentAttemptReference =
                    GeneratePaymentAttemptReference(),
                InvoiceId = invoice.InvoiceId,
                InitiatedByUserId = customerUserId,
                // Step: Add the new entity to Entity Framework change tracking so it will be
                // inserted during the next save.
                PaymentProvider = TestManualProvider,
                // Step: Add the new entity to Entity Framework change tracking so it will be
                // inserted during the next save.
                IdempotencyKey = normalizedIdempotencyKey,
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                Amount = invoice.TotalAmount,
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                CurrencyCode = invoice.CurrencyCode,
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                Status = PaymentTransactionStatus.Pending
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            };

            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            _context.PaymentTransactions.Add(payment);

            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            await _context.SaveChangesAsync(cancellationToken);
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            await transaction.CommitAsync(cancellationToken);

            payment.Invoice = invoice;

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerPaymentAttemptResult.Success(payment);
        }
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            _context.ChangeTracker.Clear();

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerPaymentAttemptResult.Failed(
                CustomerInvoicePaymentFailure.PaymentAttemptConflict
            );
        }
        catch (DbUpdateException)
        {
            _context.ChangeTracker.Clear();

            var existingPayment = await PaymentDetailsQuery()
                .FirstOrDefaultAsync(payment =>
                    payment.IdempotencyKey == normalizedIdempotencyKey,
                    cancellationToken
                );

            if (existingPayment is not null)
            {
                // Step: Enforce ownership, role, or assignment boundaries before exposing or
                // changing protected data.
                if (existingPayment.InvoiceId == invoiceId &&
                    existingPayment.InitiatedByUserId == customerUserId)
                {
                    // Step: Return a stable service outcome that the caller can translate
                    // without depending on exception text.
                    return CustomerPaymentAttemptResult.Success(
                        existingPayment,
                        isExistingAttempt: true
                    );
                }

                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return CustomerPaymentAttemptResult.Failed(
                    CustomerInvoicePaymentFailure
                        .IdempotencyKeyAlreadyUsed
                );
            }

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerPaymentAttemptResult.Failed(
                CustomerInvoicePaymentFailure.PaymentAttemptConflict
            );
        }
    }

    // Purpose:
    // Builds the reusable detailed invoice query including booking, vehicle, service, items,
    // and payments.
    //
    // Called by:
    // Other methods inside CustomerInvoicePaymentService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - None; required context comes from injected dependencies or the current service state.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A IQueryable<Invoice> used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private IQueryable<Invoice> InvoiceDetailsQuery()
    {
        return _context.Invoices
            .AsNoTracking()
            .Include(invoice => invoice.Booking)
                .ThenInclude(booking => booking.CustomerUser)
            .Include(invoice => invoice.Booking)
                .ThenInclude(booking => booking.Vehicle)
            .Include(invoice => invoice.IssuedByUser)
            .Include(invoice => invoice.InvoiceLineItems)
            .Include(invoice => invoice.PaymentTransactions);
    }

    // Purpose:
    // Builds the reusable payment query including the related invoice and booking data.
    //
    // Called by:
    // Other methods inside CustomerInvoicePaymentService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - None; required context comes from injected dependencies or the current service state.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A IQueryable<PaymentTransaction> used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private IQueryable<PaymentTransaction> PaymentDetailsQuery()
    {
        return _context.PaymentTransactions
            .AsNoTracking()
            .Include(payment => payment.Invoice);
    }

    // Purpose:
    // Maps a payment entity into the compact payment summary used in paginated customer
    // history.
    //
    // Called by:
    // Other methods inside CustomerInvoicePaymentService; this helper is not exposed directly
    // to controllers.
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
    // - A CustomerInvoiceSummary used by the calling workflow.
    //
    // Expected failure cases:
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    private static CustomerInvoiceSummary ToSummary(Invoice invoice)
    {
        var latestSuccessfulPayment = invoice.PaymentTransactions
            .Where(payment =>
                payment.Status == PaymentTransactionStatus.Succeeded
            )
            .OrderByDescending(payment =>
                payment.CompletedAt ?? payment.CreatedAt
            )
            .FirstOrDefault();

        var latestPayment = invoice.Status == InvoiceStatus.Paid
            ? latestSuccessfulPayment
            : invoice.PaymentTransactions
                .OrderByDescending(payment => payment.CreatedAt)
                .FirstOrDefault();

        // Step: Map the approved fields into the result contract returned to the caller.
        return new CustomerInvoiceSummary
        {
            Invoice = invoice,
            LatestPayment = latestPayment
        };
    }

    // Purpose:
    // Generates a unique application reference used to correlate a payment attempt across the
    // AutoCare workflow.
    //
    // Called by:
    // Other methods inside CustomerInvoicePaymentService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - None; required context comes from injected dependencies or the current service state.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static string GeneratePaymentAttemptReference()
    {
        return $"PAY-{DateTime.UtcNow:yyyyMMdd}-" +
               Guid.NewGuid()
                   .ToString("N")[..8]
                   .ToUpperInvariant();
    }

    // Purpose:
    // Trims a required text value before validation or persistence.
    //
    // Called by:
    // Other methods inside CustomerInvoicePaymentService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - value: The successful value to store in the operation result.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string? used by the calling workflow.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    private static string? NormalizeRequiredValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    // Purpose:
    // Rejects a missing customer user ID before customer-owned financial data is accessed.
    //
    // Called by:
    // Other methods inside CustomerInvoicePaymentService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - customerUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    //
    // Returns:
    // - Completion when the operation has finished; state changes are visible through the
    // shared unit of work or external integration.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    private static void EnsureCustomerUserId(string customerUserId)
    {
        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentException(
                "An authenticated customer is required.",
                nameof(customerUserId)
            );
        }
    }
}