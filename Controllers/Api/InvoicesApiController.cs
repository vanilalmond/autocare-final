using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.Invoices;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles invoices HTTP requests under /api/invoices. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Access is restricted by the controller authorization policy (AppRoles.Customer).
[ApiController]
[Route("api/invoices")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Customer
)]
public class InvoicesApiController : ControllerBase
{
    private readonly ICustomerInvoicePaymentService
        _customerInvoicePaymentService;

    // Purpose:
    // Initializes InvoicesApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates InvoicesApiController.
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
    public InvoicesApiController(
        ICustomerInvoicePaymentService customerInvoicePaymentService
    )
    {
        // Step: Store the injected dependency for use by the component operations.
        _customerInvoicePaymentService =
            customerInvoicePaymentService;
    }

    // Purpose:
    // Retrieves invoices belonging to the currently authenticated user while enforcing account-level data isolation.
    //
    // Called by:
    // The GET /api/invoices endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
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
    public async Task<ActionResult<ApiResponse<List<InvoiceResponse>>>>
        GetMyInvoices()
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the get my invoices operation to customer invoice payment service, which owns the related business rules.
        var invoices = await _customerInvoicePaymentService
            .GetMyInvoicesAsync(
                customerUserId,
                HttpContext.RequestAborted
            );

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<List<InvoiceResponse>>.SuccessResponse(
                invoices
                    .Select(summary =>
                        CustomerInvoicePaymentResponseMapper
                            .ToInvoiceResponse(summary.Invoice)
                    )
                    .ToList(),
                "Invoices retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves invoice required by the current workflow and returns a controlled result when the requested data is unavailable.
    //
    // Called by:
    // The GET /api/invoices/{invoiceId:guid} endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - invoiceId: The unique identifier used to locate or scope the relevant invoice record.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Maps internal entities or service results into DTOs defined by the public API contract.
    // 4. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - HTTP 404 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpGet("{invoiceId:guid}")]
    public async Task<ActionResult<ApiResponse<InvoiceResponse>>> GetInvoice(
        Guid invoiceId
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the get invoice operation to customer invoice payment service, which owns the related business rules.
        var invoiceSummary = await _customerInvoicePaymentService
            .GetInvoiceAsync(
                customerUserId,
                invoiceId,
                HttpContext.RequestAborted
            );

        // Step: Stop when the required record or value could not be found.
        if (invoiceSummary is null)
        {
            return NotFound(new ApiErrorResponse
            {
                Code = "INVOICE_NOT_FOUND",
                Message = "Invoice not found.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<InvoiceResponse>.SuccessResponse(
                CustomerInvoicePaymentResponseMapper.ToInvoiceResponse(
                    invoiceSummary.Invoice
                ),
                "Invoice retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Reads the current authenticated user identifier from the claims stored in the JWT access token.
    //
    // Called by:
    // Other methods in InvoicesApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Other methods in InvoicesApiController; this helper is not exposed as a separate HTTP endpoint.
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
