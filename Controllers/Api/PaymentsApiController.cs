using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.Payments;
using AutoCare.Models.Enums;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles payments HTTP requests under /api/payments. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Access is restricted by the controller authorization policy (AppRoles.Customer).
[ApiController]
[Route("api/payments")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Customer
)]
public class PaymentsApiController : ControllerBase
{
    private readonly ICustomerInvoicePaymentService
        _customerInvoicePaymentService;

    // Purpose:
    // Initializes PaymentsApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates PaymentsApiController.
    //
    // Inputs:
    // - customerInvoicePaymentService: The injected application abstraction responsible for its related workflow or external integration.
    //
    // Process:
    // 1. Stores the dependencies supplied by ASP.NET Core dependency injection so later request handlers can reuse them.
    //
    // Returns:
    // - A fully initialized controller instance ready to process requests.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    public PaymentsApiController(
        ICustomerInvoicePaymentService customerInvoicePaymentService
    )
    {
        // Step: Store the injected dependency for use by the component operations.
        _customerInvoicePaymentService =
            customerInvoicePaymentService;
    }

    // Purpose:
    // Creates payment attempt after validating the request, authenticated user, ownership rules, and applicable business constraints.
    //
    // Called by:
    // The POST /api/payments/invoices/{invoiceId:guid}/attempt endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - invoiceId: The unique identifier used to locate or scope the relevant invoice record.
    // - request: The request DTO containing the values submitted by the API caller.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - HTTP 201 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    [HttpPost("invoices/{invoiceId:guid}/attempt")]
    public async Task<
        ActionResult<ApiResponse<PaymentTransactionResponse>>
    > CreatePaymentAttempt(
        Guid invoiceId,
        [FromBody] CreatePaymentAttemptRequest request
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the create payment attempt operation to customer invoice payment service, which owns the related business rules.
        var result = await _customerInvoicePaymentService
            .CreatePaymentAttemptAsync(
                customerUserId,
                invoiceId,
                request.IdempotencyKey,
                HttpContext.RequestAborted
            );

        // Step: Handle the failed operation result before returning a success response.
        if (!result.Succeeded)
        {
            return PaymentAttemptFailureResponse(result.Failure);
        }

        var message = result.IsExistingAttempt
            ? "Existing payment attempt returned successfully."
            : "Payment attempt created successfully.";

        // Step: Evaluate the relevant validation or business condition before continuing.
        if (result.IsExistingAttempt)
        {
            return Ok(
                ApiResponse<PaymentTransactionResponse>.SuccessResponse(
                    CustomerInvoicePaymentResponseMapper
                        .ToPaymentResponse(result.Payment!),
                    message,
                    HttpContext.TraceIdentifier
                )
            );
        }

        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return CreatedAtAction(
            nameof(GetPayment),
            new
            {
                paymentTransactionId =
                    result.Payment!.PaymentTransactionId
            },
            ApiResponse<PaymentTransactionResponse>.SuccessResponse(
                CustomerInvoicePaymentResponseMapper
                    .ToPaymentResponse(result.Payment),
                message,
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves payments belonging to the currently authenticated user while enforcing account-level data isolation.
    //
    // Called by:
    // The GET /api/payments endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - status: The status value supplied by model binding or the calling method.
    // - pageNumber: A pagination value controlling which records are returned.
    // - pageSize: A pagination value controlling which records are returned.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Maps internal entities or service results into DTOs defined by the public API contract.
    // 4. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    [HttpGet]
    public async Task<
        ActionResult<ApiResponse<PagedResult<PaymentTransactionResponse>>>
    > GetMyPayments(
        [FromQuery] PaymentTransactionStatus? status = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the get my payments operation to customer invoice payment service, which owns the related business rules.
        var page = await _customerInvoicePaymentService
            .GetMyPaymentsAsync(
                customerUserId,
                status,
                pageNumber,
                pageSize,
                HttpContext.RequestAborted
            );

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<PagedResult<PaymentTransactionResponse>>
                .SuccessResponse(
                    new PagedResult<PaymentTransactionResponse>
                    {
                        Items = page.Items
                            .Select(
                                CustomerInvoicePaymentResponseMapper
                                    .ToPaymentResponse
                            )
                            .ToList(),
                        PageNumber = page.PageNumber,
                        PageSize = page.PageSize,
                        TotalCount = page.TotalCount
                    },
                    "Payment attempts retrieved successfully.",
                    HttpContext.TraceIdentifier
                )
        );
    }

    // Purpose:
    // Retrieves payment required by the current workflow and returns a controlled result when the requested data is unavailable.
    //
    // Called by:
    // The GET /api/payments/{paymentTransactionId:guid} endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - paymentTransactionId: The unique identifier used to locate or scope the relevant payment transaction record.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - HTTP 404 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpGet("{paymentTransactionId:guid}")]
    public async Task<
        ActionResult<ApiResponse<PaymentTransactionResponse>>
    > GetPayment(Guid paymentTransactionId)
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the get payment operation to customer invoice payment service, which owns the related business rules.
        var payment = await _customerInvoicePaymentService
            .GetPaymentAsync(
                customerUserId,
                paymentTransactionId,
                HttpContext.RequestAborted
            );

        // Step: Stop when the required record or value could not be found.
        if (payment is null)
        {
            return NotFound(new ApiErrorResponse
            {
                Code = "PAYMENT_TRANSACTION_NOT_FOUND",
                Message = "Payment transaction not found.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<PaymentTransactionResponse>.SuccessResponse(
                CustomerInvoicePaymentResponseMapper
                    .ToPaymentResponse(payment),
                "Payment attempt retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Maps internal application data into payment attempt failure so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in PaymentsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - failure: The failure value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A ObjectResult used by the calling controller method.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    // - Submitted data is missing, malformed, or violates a validation rule.
    // - The requested state change conflicts with current data or another request updated the record first.
    private ObjectResult PaymentAttemptFailureResponse(
        CustomerInvoicePaymentFailure failure
    )
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return failure switch
        {
            CustomerInvoicePaymentFailure.IdempotencyKeyRequired =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "IDEMPOTENCY_KEY_REQUIRED",
                    Message = "A valid idempotency key is required.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerInvoicePaymentFailure.InvoiceNotFound =>
                NotFound(new ApiErrorResponse
                {
                    Code = "INVOICE_NOT_FOUND",
                    Message = "Invoice not found.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerInvoicePaymentFailure.InvoiceNotPayable =>
                Conflict(new ApiErrorResponse
                {
                    Code = "INVOICE_NOT_PAYABLE",
                    Message =
                        "Only issued invoices can have a payment attempt created.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerInvoicePaymentFailure
                .PendingPaymentAttemptExists =>
                Conflict(new ApiErrorResponse
                {
                    Code = "PENDING_PAYMENT_ATTEMPT_EXISTS",
                    Message =
                        "A payment attempt is already pending for this invoice.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerInvoicePaymentFailure
                .IdempotencyKeyAlreadyUsed =>
                Conflict(new ApiErrorResponse
                {
                    Code = "IDEMPOTENCY_KEY_ALREADY_USED",
                    Message =
                        "This idempotency key was already used for another payment request.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            CustomerInvoicePaymentFailure.PaymentAttemptConflict =>
                Conflict(new ApiErrorResponse
                {
                    Code = "PAYMENT_ATTEMPT_CONFLICT",
                    Message =
                        "The payment attempt could not be created. Refresh and try again.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "PAYMENT_ATTEMPT_FAILED",
                    Message =
                        "The payment attempt could not be created.",
                    TraceId = HttpContext.TraceIdentifier
                }
            )
        };
    }

    // Purpose:
    // Reads the current authenticated user identifier from the claims stored in the JWT access token.
    //
    // Called by:
    // Other methods in PaymentsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    //
    // Returns:
    // - A string? used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private string? GetCurrentUserId()
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    // Purpose:
    // Builds the standard HTTP 401 response returned when the authenticated user cannot be identified.
    //
    // Called by:
    // Other methods in PaymentsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A UnauthorizedObjectResult used by the calling controller method.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    private UnauthorizedObjectResult UnauthorizedResponse()
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return Unauthorized(new ApiErrorResponse
        {
            Code = "UNAUTHENTICATED",
            Message = "Authentication is required.",
            TraceId = HttpContext.TraceIdentifier
        });
    }
}
