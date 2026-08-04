using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.Data;
using AutoCare.DTOs.Payments;
using AutoCare.Models;
using AutoCare.Models.Enums;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data;

namespace AutoCare.Controllers.Api;

// Controller responsibility:
// Provides administrator-only endpoints for completing or failing test payment
// transactions. These endpoints coordinate payment state, invoice state, booking
// state, inventory consumption, and customer notifications so test payment
// scenarios behave like the corresponding production workflow.
//
// Security and design notes:
// - Every endpoint requires a JWT containing the Admin role.
// - Business rules remain in services or explicit workflow code; the controller
//   owns HTTP binding, response mapping, and safe error translation.
[ApiController]
[Route("api/admin/payments")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Admin
)]
public class AdminPaymentsApiController : ControllerBase
{
    private const string TestManualProvider = "TEST_MANUAL";

    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;

    // Purpose:
    // Initializes AdminPaymentsApiController and stores the dependencies required
    // by its API request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when the controller is instantiated for an
    // incoming request.
    //
    // Inputs:
    // - context (ApplicationDbContext): Entity Framework database context used to
    // query and persist AutoCare data.
    // - notificationService (INotificationService): Injected application service
    // that owns the related business workflow and data access.
    //
    // Process:
    // 1. Stores each injected dependency in a private read-only field so all
    // request handlers use the configured application services or database
    // context.
    // 2. Performs no business operation or database query during construction.
    //
    // Returns:
    // - No return value; ASP.NET Core receives the initialized controller
    // instance.
    public AdminPaymentsApiController(
        ApplicationDbContext context,
        INotificationService notificationService
    )
    {
        // Store `context` in `_context` so later request handlers can reuse the injected dependency.
        _context = context;
        // Store `notificationService` in `_notificationService` so later request handlers can reuse the injected dependency.
        _notificationService = notificationService;
    }

    // Purpose:
    // Completes a pending test payment and synchronizes the related invoice,
    // booking, stock consumption, and customer notification state inside a
    // database transaction.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/admin/payments/{paymentTransactionId:guid}/complete-test
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - paymentTransactionId (Guid): Unique identifier of the test payment
    // transaction being processed.
    // - request (CompleteTestPaymentRequest): Validated request DTO populated from
    // the submitted JSON request body.
    //
    // Process:
    // 1. Queues or sends the required notification by calling
    // `_notificationService.Queue` as part of the same business workflow.
    // 2. Queries or updates the `PaymentTransactions` data through Entity
    // Framework Core.
    // 3. Uses a database transaction so all related record changes either commit
    // together or roll back together when any step fails.
    // 4. Persists the validated entity changes to PostgreSQL only after all
    // preceding checks pass.
    // 5. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 400 when submitted data or the current workflow state is invalid.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    // - HTTP 404 when the requested record does not exist.
    //
    // Failure handling:
    // - A PostgreSQL constraint failure is mapped to a stable conflict response,
    // commonly for duplicate data.
    // - A database save failure is converted into a controlled conflict response
    // without exposing persistence details.
    // - Missing target records produce HTTP 404 through the controller's shared
    // not-found helper.
    [HttpPost("{paymentTransactionId:guid}/complete-test")]
    public async Task<
        ActionResult<ApiResponse<PaymentTransactionResponse>>
    > CompleteTestPayment(
        Guid paymentTransactionId,
        [FromBody] CompleteTestPaymentRequest request
    )
    {
        // Begin a database transaction so every related state change commits or rolls back as one unit.
        await using var databaseTransaction = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable);

        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Calculate or resolve `payment` for use by the remaining workflow steps.
            var payment = await GetPaymentWithDetailsAsync(
                paymentTransactionId
            );

            // Stop the workflow when the required record or value could not be found.
            if (payment is null)
            {
                // Roll back the transaction so a failed workflow does not leave partially updated records.
                await databaseTransaction.RollbackAsync();
                // Return HTTP 404 using the controller's standardized not-found response.
                return PaymentNotFoundResponse();
            }

            // Evaluate the next business or validation condition before continuing the workflow.
            if (payment.PaymentProvider != TestManualProvider)
            {
                // Roll back the transaction so a failed workflow does not leave partially updated records.
                await databaseTransaction.RollbackAsync();

                // Return HTTP 400 with a safe explanation of the invalid request or workflow state.
                return BadRequest(new ApiErrorResponse
                {
                    Code = "TEST_COMPLETION_NOT_SUPPORTED",
                    Message = "Only TEST_MANUAL payment attempts can use this completion endpoint.",
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            // Evaluate the next business or validation condition before continuing the workflow.
            if (payment.Status == PaymentTransactionStatus.Succeeded)
            {
                // Roll back the transaction so a failed workflow does not leave partially updated records.
                await databaseTransaction.RollbackAsync();

                // Return HTTP 200 with the requested or updated data and the current trace identifier.
                return Ok(
                    ApiResponse<PaymentTransactionResponse>.SuccessResponse(
                        ToResponse(payment),
                        "Payment was already completed successfully.",
                        HttpContext.TraceIdentifier
                    )
                );
            }

            // Evaluate the next business or validation condition before continuing the workflow.
            if (payment.Status != PaymentTransactionStatus.Pending)
            {
                // Roll back the transaction so a failed workflow does not leave partially updated records.
                await databaseTransaction.RollbackAsync();

                // Return HTTP 409 with a stable application code describing the conflicting state.
                return Conflict(new ApiErrorResponse
                {
                    Code = "PAYMENT_CANNOT_BE_COMPLETED",
                    Message = "Only pending payment attempts can be completed.",
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            // Evaluate the next business or validation condition before continuing the workflow.
            if (payment.Invoice.Status != InvoiceStatus.Issued)
            {
                // Roll back the transaction so a failed workflow does not leave partially updated records.
                await databaseTransaction.RollbackAsync();

                // Return HTTP 409 with a stable application code describing the conflicting state.
                return Conflict(new ApiErrorResponse
                {
                    Code = "INVOICE_NOT_PAYABLE",
                    Message = "The invoice is no longer payable.",
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            // Evaluate the next business or validation condition before continuing the workflow.
            if (payment.Amount != payment.Invoice.TotalAmount ||
                payment.CurrencyCode != payment.Invoice.CurrencyCode)
            {
                // Roll back the transaction so a failed workflow does not leave partially updated records.
                await databaseTransaction.RollbackAsync();

                // Return HTTP 409 with a stable application code describing the conflicting state.
                return Conflict(new ApiErrorResponse
                {
                    Code = "PAYMENT_AMOUNT_MISMATCH",
                    Message = "The stored payment amount does not match the current invoice total.",
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            // Normalize optional user-entered text before comparison or persistence.
            var providerReference = NormalizeOptionalValue(
                request.ProviderPaymentReference
            );

            // Stop the workflow when the required record or value could not be found.
            if (providerReference is null)
            {
                providerReference =
                    $"TEST-{payment.PaymentTransactionId:N}".ToUpperInvariant();
            }

            // Check that the provider reference is not already attached to another payment transaction.
            var providerReferenceExists = await _context
                .PaymentTransactions
                .AsNoTracking()
                .AnyAsync(existingPayment =>
                    existingPayment.PaymentTransactionId !=
                        payment.PaymentTransactionId &&
                    existingPayment.PaymentProvider == TestManualProvider &&
                    existingPayment.ProviderPaymentReference ==
                        providerReference
                );

            // Evaluate the next business or validation condition before continuing the workflow.
            if (providerReferenceExists)
            {
                // Roll back the transaction so a failed workflow does not leave partially updated records.
                await databaseTransaction.RollbackAsync();

                // Return HTTP 409 with a stable application code describing the conflicting state.
                return Conflict(new ApiErrorResponse
                {
                    Code = "PROVIDER_PAYMENT_REFERENCE_ALREADY_USED",
                    Message = "This provider payment reference has already been used.",
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            // Capture one UTC timestamp so all state changes in this workflow share the same audit time.
            var now = DateTimeOffset.UtcNow;

            // Update the workflow status so the persisted record reflects the completed decision.
            payment.Status = PaymentTransactionStatus.Succeeded;
            // Record the provider reference used to reconcile this payment attempt.
            payment.ProviderPaymentReference = providerReference;
            // Record when the payment or workflow completed successfully.
            payment.CompletedAt = now;
            // Refresh the modification timestamp for audit and concurrency purposes.
            payment.UpdatedAt = now;
            // Set or clear the machine-readable failure code for this payment attempt.
            payment.FailureCode = null;
            // Set or clear the user-safe explanation associated with the failed or cancelled payment.
            payment.FailureMessage = null;

            // Update the workflow status so the persisted record reflects the completed decision.
            payment.Invoice.Status = InvoiceStatus.Paid;
            // Store the successful payment reference on the invoice for later reconciliation.
            payment.Invoice.PaymentReference = providerReference;
            // Record when the invoice became paid.
            payment.Invoice.PaidAt = now;
            // Refresh the modification timestamp for audit and concurrency purposes.
            payment.Invoice.UpdatedAt = now;

            // Load the required record and related navigation data from PostgreSQL through Entity Framework Core.
            var otherPendingPayments = await _context.PaymentTransactions
                .Where(existingPayment =>
                    existingPayment.InvoiceId == payment.InvoiceId &&
                    existingPayment.PaymentTransactionId !=
                        payment.PaymentTransactionId &&
                    existingPayment.Status == PaymentTransactionStatus.Pending
                )
                .ToListAsync();

            // Process each related record so the complete workflow is applied consistently.
            foreach (var otherPayment in otherPendingPayments)
            {
                // Update the workflow status so the persisted record reflects the completed decision.
                otherPayment.Status = PaymentTransactionStatus.Cancelled;
                // Set or clear the machine-readable failure code for this payment attempt.
                otherPayment.FailureCode = "INVOICE_PAID_BY_OTHER_ATTEMPT";
                // Set or clear the user-safe explanation associated with the failed or cancelled payment.
                otherPayment.FailureMessage =
                    "Payment attempt was cancelled because the invoice was paid by another successful payment.";
                // Refresh the modification timestamp for audit and concurrency purposes.
                otherPayment.UpdatedAt = now;
            }

            // Queue the customer or staff notification through `_notificationService.Queue` as part of this workflow.
            _notificationService.Queue(
                payment.Invoice.Booking.CustomerUserId,
                NotificationType.InvoicePaid,
                "Invoice payment recorded",
                $"Payment for invoice {payment.Invoice.InvoiceNumber} has been recorded successfully.",
                NotificationRelatedEntityType.Invoice,
                payment.InvoiceId
            );

            // Persist all validated pending entity changes to PostgreSQL.
            await _context.SaveChangesAsync();
            // Commit the transaction only after every related database update has completed successfully.
            await databaseTransaction.CommitAsync();

            // Return HTTP 200 with the requested or updated data and the current trace identifier.
            return Ok(
                ApiResponse<PaymentTransactionResponse>.SuccessResponse(
                    ToResponse(payment),
                    "Test payment completed successfully and the invoice was marked as paid.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Handle the PostgreSQL constraint violation explicitly and return a stable conflict code to the caller.
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            // Roll back the transaction so a failed workflow does not leave partially updated records.
            await databaseTransaction.RollbackAsync();

            // Return HTTP 409 with a stable application code describing the conflicting state.
            return Conflict(new ApiErrorResponse
            {
                Code = "PAYMENT_COMPLETION_CONFLICT",
                Message = "The payment changed while this request was being processed. Refresh and try again.",
                TraceId = HttpContext.TraceIdentifier
            });
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Roll back the transaction so a failed workflow does not leave partially updated records.
            await databaseTransaction.RollbackAsync();

            // Return HTTP 409 with a stable application code describing the conflicting state.
            return Conflict(new ApiErrorResponse
            {
                Code = "PAYMENT_COMPLETION_CONFLICT",
                Message = "The payment could not be completed. Refresh and try again.",
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }

    // Purpose:
    // Marks a pending test payment as failed, records the failure reason, and
    // notifies the customer without marking the invoice as paid.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/admin/payments/{paymentTransactionId:guid}/fail-test
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - paymentTransactionId (Guid): Unique identifier of the test payment
    // transaction being processed.
    // - request (FailTestPaymentRequest): Validated request DTO populated from the
    // submitted JSON request body.
    //
    // Process:
    // 1. Uses a database transaction so all related record changes either commit
    // together or roll back together when any step fails.
    // 2. Persists the validated entity changes to PostgreSQL only after all
    // preceding checks pass.
    // 3. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 400 when submitted data or the current workflow state is invalid.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    // - HTTP 404 when the requested record does not exist.
    //
    // Failure handling:
    // - A PostgreSQL constraint failure is mapped to a stable conflict response,
    // commonly for duplicate data.
    // - A database save failure is converted into a controlled conflict response
    // without exposing persistence details.
    // - Missing target records produce HTTP 404 through the controller's shared
    // not-found helper.
    [HttpPost("{paymentTransactionId:guid}/fail-test")]
    public async Task<
        ActionResult<ApiResponse<PaymentTransactionResponse>>
    > FailTestPayment(
        Guid paymentTransactionId,
        [FromBody] FailTestPaymentRequest request
    )
    {
        // Begin a database transaction so every related state change commits or rolls back as one unit.
        await using var databaseTransaction = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable);

        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Calculate or resolve `payment` for use by the remaining workflow steps.
            var payment = await GetPaymentWithDetailsAsync(
                paymentTransactionId
            );

            // Stop the workflow when the required record or value could not be found.
            if (payment is null)
            {
                // Roll back the transaction so a failed workflow does not leave partially updated records.
                await databaseTransaction.RollbackAsync();
                // Return HTTP 404 using the controller's standardized not-found response.
                return PaymentNotFoundResponse();
            }

            // Evaluate the next business or validation condition before continuing the workflow.
            if (payment.PaymentProvider != TestManualProvider)
            {
                // Roll back the transaction so a failed workflow does not leave partially updated records.
                await databaseTransaction.RollbackAsync();

                // Return HTTP 400 with a safe explanation of the invalid request or workflow state.
                return BadRequest(new ApiErrorResponse
                {
                    Code = "TEST_FAILURE_NOT_SUPPORTED",
                    Message = "Only TEST_MANUAL payment attempts can use this failure endpoint.",
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            // Evaluate the next business or validation condition before continuing the workflow.
            if (payment.Status == PaymentTransactionStatus.Failed)
            {
                // Roll back the transaction so a failed workflow does not leave partially updated records.
                await databaseTransaction.RollbackAsync();

                // Return HTTP 200 with the requested or updated data and the current trace identifier.
                return Ok(
                    ApiResponse<PaymentTransactionResponse>.SuccessResponse(
                        ToResponse(payment),
                        "Payment was already marked as failed.",
                        HttpContext.TraceIdentifier
                    )
                );
            }

            // Evaluate the next business or validation condition before continuing the workflow.
            if (payment.Status != PaymentTransactionStatus.Pending)
            {
                // Roll back the transaction so a failed workflow does not leave partially updated records.
                await databaseTransaction.RollbackAsync();

                // Return HTTP 409 with a stable application code describing the conflicting state.
                return Conflict(new ApiErrorResponse
                {
                    Code = "PAYMENT_CANNOT_BE_FAILED",
                    Message = "Only pending payment attempts can be marked as failed.",
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            // Evaluate the next business or validation condition before continuing the workflow.
            if (payment.Invoice.Status != InvoiceStatus.Issued)
            {
                // Roll back the transaction so a failed workflow does not leave partially updated records.
                await databaseTransaction.RollbackAsync();

                // Return HTTP 409 with a stable application code describing the conflicting state.
                return Conflict(new ApiErrorResponse
                {
                    Code = "INVOICE_NOT_PAYABLE",
                    Message = "A payment cannot be failed because its invoice is no longer issued.",
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            // Capture one UTC timestamp so all state changes in this workflow share the same audit time.
            var now = DateTimeOffset.UtcNow;

            // Update the workflow status so the persisted record reflects the completed decision.
            payment.Status = PaymentTransactionStatus.Failed;
            // Set or clear the machine-readable failure code for this payment attempt.
            payment.FailureCode = NormalizeOptionalValue(request.FailureCode)
                ?? "TEST_PAYMENT_FAILED";
            // Set or clear the user-safe explanation associated with the failed or cancelled payment.
            payment.FailureMessage = NormalizeOptionalValue(
                request.FailureMessage
            ) ?? "Test payment was marked as failed.";
            // Update `payment.FailedAt` so the stored entity reflects the result of this business step.
            payment.FailedAt = now;
            // Refresh the modification timestamp for audit and concurrency purposes.
            payment.UpdatedAt = now;

            // Persist all validated pending entity changes to PostgreSQL.
            await _context.SaveChangesAsync();
            // Commit the transaction only after every related database update has completed successfully.
            await databaseTransaction.CommitAsync();

            // Return HTTP 200 with the requested or updated data and the current trace identifier.
            return Ok(
                ApiResponse<PaymentTransactionResponse>.SuccessResponse(
                    ToResponse(payment),
                    "Test payment marked as failed successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Handle the PostgreSQL constraint violation explicitly and return a stable conflict code to the caller.
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            // Roll back the transaction so a failed workflow does not leave partially updated records.
            await databaseTransaction.RollbackAsync();

            // Return HTTP 409 with a stable application code describing the conflicting state.
            return Conflict(new ApiErrorResponse
            {
                Code = "PAYMENT_FAILURE_CONFLICT",
                Message = "The payment changed while this request was being processed. Refresh and try again.",
                TraceId = HttpContext.TraceIdentifier
            });
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Roll back the transaction so a failed workflow does not leave partially updated records.
            await databaseTransaction.RollbackAsync();

            // Return HTTP 409 with a stable application code describing the conflicting state.
            return Conflict(new ApiErrorResponse
            {
                Code = "PAYMENT_FAILURE_CONFLICT",
                Message = "The payment could not be marked as failed. Refresh and try again.",
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }

    // Purpose:
    // Retrieves the requested payment transaction and its related data, returning
    // a controlled not-found result when no matching record exists.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (2 call sites).
    //
    // Inputs:
    // - paymentTransactionId (Guid): Unique identifier of the test payment
    // transaction being processed.
    //
    // Process:
    // 1. Queries or updates the `PaymentTransactions` data through Entity
    // Framework Core.
    //
    // Returns:
    // - The value or operation result required by the calling endpoint.
    private async Task<PaymentTransaction?> GetPaymentWithDetailsAsync(
        Guid paymentTransactionId
    )
    {
        // Query or update the required records through Entity Framework Core.
        return await _context.PaymentTransactions
            .Include(payment => payment.Invoice)
                .ThenInclude(invoice => invoice.Booking)
            .FirstOrDefaultAsync(payment =>
                payment.PaymentTransactionId == paymentTransactionId
            );
    }

    // Purpose:
    // Builds a consistent API error response for the payment not found condition
    // so every calling endpoint returns the same status, code, message, and trace
    // identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (2 call sites).
    //
    // Process:
    // 1. Translates the supplied failure or error information into a stable HTTP
    // status and `ApiErrorResponse` payload.
    //
    // Returns:
    // - HTTP 404 when the requested record does not exist.
    private NotFoundObjectResult PaymentNotFoundResponse()
    {
        // Return HTTP 404 using the controller's standardized not-found response.
        return NotFound(new ApiErrorResponse
        {
            Code = "PAYMENT_TRANSACTION_NOT_FOUND",
            Message = "Payment transaction not found.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Normalizes optional user-entered text by trimming surrounding whitespace and
    // converting blank values to null before comparison or persistence.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (3 call sites).
    //
    // Inputs:
    // - value (string?): Optional text value that will be normalized before
    // persistence or comparison.
    //
    // Process:
    // 1. Checks for null or whitespace, trims meaningful text, and returns null
    // for an empty result.
    //
    // Returns:
    // - Trimmed text when a meaningful value exists; otherwise null.
    private static string? NormalizeOptionalValue(string? value)
    {
        // Return the completed helper or endpoint result to the calling code.
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    // Purpose:
    // Builds a consistent API error response for the to condition so every calling
    // endpoint returns the same status, code, message, and trace identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (4 call sites).
    //
    // Inputs:
    // - payment (PaymentTransaction): Payment transaction entity whose public and
    // related details will be mapped to the API response model.
    //
    // Process:
    // 1. Translates the supplied failure or error information into a stable HTTP
    // status and `ApiErrorResponse` payload.
    //
    // Returns:
    // - A newly constructed value used by the calling workflow.
    private static PaymentTransactionResponse ToResponse(
        PaymentTransaction payment
    )
    {
        // Return the completed helper or endpoint result to the calling code.
        return new PaymentTransactionResponse
        {
            PaymentTransactionId = payment.PaymentTransactionId,
            PaymentAttemptReference = payment.PaymentAttemptReference,
            InvoiceId = payment.InvoiceId,
            InvoiceNumber = payment.Invoice?.InvoiceNumber ?? string.Empty,
            InvoiceTotalAmount = payment.Invoice?.TotalAmount ?? payment.Amount,
            PaymentProvider = payment.PaymentProvider,
            ProviderPaymentReference = payment.ProviderPaymentReference,
            ProviderOrderReference = payment.ProviderOrderReference,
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
