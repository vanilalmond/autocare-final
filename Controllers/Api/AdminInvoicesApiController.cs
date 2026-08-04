using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.Data;
using AutoCare.DTOs.Invoices;
using AutoCare.Models;
using AutoCare.Models.Enums;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller responsibility:
// Provides administrator-only endpoints for listing invoices, retrieving invoice
// details, creating an invoice from a completed booking, and manually marking an
// invoice as paid. The controller coordinates booking, repair recommendation,
// invoice line-item, payment, and notification data while preserving consistency
// through Entity Framework transactions.
//
// Security and design notes:
// - Every endpoint requires a JWT containing the Admin role.
// - Business rules remain in services or explicit workflow code; the controller
//   owns HTTP binding, response mapping, and safe error translation.
[ApiController]
[Route("api/admin/invoices")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Admin
)]
public class AdminInvoicesApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;

    // Purpose:
    // Initializes AdminInvoicesApiController and stores the dependencies required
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
    public AdminInvoicesApiController(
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
    // Retrieves invoices for the administration portal with optional status
    // filtering and complete booking and customer context.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/invoices
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - status (InvoiceStatus?): Optional status value used to limit the returned
    // records.
    // - pageNumber (int): One-based page number requested by the API caller.
    // - pageSize (int): Maximum number of records to include in the returned page.
    //
    // Process:
    // 1. Queries or updates the `Invoices` data through Entity Framework Core.
    // 2. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    [HttpGet]
    public async Task<
        ActionResult<ApiResponse<PagedResult<InvoiceResponse>>>
    > GetInvoices(
        [FromQuery] InvoiceStatus? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10
    )
    {
        // Clamp the requested page number to at least 1 so pagination cannot use a negative or zero offset.
        pageNumber = Math.Max(pageNumber, 1);
        // Limit the requested page size to the supported range so one request cannot load an excessive result set.
        pageSize = Math.Clamp(pageSize, 1, 50);

        // Build the base Entity Framework query, including related records required by the response.
        var query = _context.Invoices
            .AsNoTracking()
            .Include(invoice => invoice.Booking)
                .ThenInclude(booking => booking.CustomerUser)
            .Include(invoice => invoice.Booking)
                .ThenInclude(booking => booking.Vehicle)
            .Include(invoice => invoice.IssuedByUser)
            .Include(invoice => invoice.InvoiceLineItems)
            .AsQueryable();

        // Evaluate the next business or validation condition before continuing the workflow.
        if (status.HasValue)
        {
            // Apply the optional filter to the reusable Entity Framework query before counting and paging the results.
            query = query.Where(invoice => invoice.Status == status.Value);
        }

        // Count the filtered records before paging so the frontend can calculate the total number of pages.
        var totalCount = await query.CountAsync();

        // Calculate or resolve `invoices` for use by the remaining workflow steps.
        var invoices = await query
            .OrderByDescending(invoice => invoice.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Build a new `PagedResult<InvoiceResponse>` from the validated values required by this workflow.
        var result = new PagedResult<InvoiceResponse>
        {
            Items = invoices.Select(ToResponse).ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<PagedResult<InvoiceResponse>>.SuccessResponse(
                result,
                "Invoices retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves the requested invoice and its related data, returning a controlled
    // not-found result when no matching record exists.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/invoices/{invoiceId:guid}
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - invoiceId (Guid): Unique identifier of the invoice being read or changed.
    //
    // Process:
    // 1. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 404 when the requested record does not exist.
    //
    // Failure handling:
    // - Missing target records produce HTTP 404 through the controller's shared
    // not-found helper.
    [HttpGet("{invoiceId:guid}")]
    public async Task<ActionResult<ApiResponse<InvoiceResponse>>> GetInvoice(
        Guid invoiceId
    )
    {
        // Calculate or resolve `invoice` for use by the remaining workflow steps.
        var invoice = await GetInvoiceWithDetailsAsync(invoiceId);

        // Stop the workflow when the required record or value could not be found.
        if (invoice is null)
        {
            // Return HTTP 404 using the controller's standardized not-found response.
            return InvoiceNotFoundResponse();
        }

        // Map internal entities into API response DTOs so persistence-only data is not exposed.
        return Ok(
            ApiResponse<InvoiceResponse>.SuccessResponse(
                ToResponse(invoice),
                "Invoice retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Creates a single invoice for a completed booking, combining the base
    // service, approved repair recommendations, taxes, and supplied adjustments
    // into persisted line items.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/admin/invoices/booking/{bookingId:guid}
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - bookingId (Guid): Unique identifier of the booking being read or changed.
    // - request (CreateInvoiceRequest): Validated request DTO populated from the
    // submitted JSON request body.
    //
    // Process:
    // 1. Resolves the authenticated administrator or user ID from JWT claims
    // before performing an attributable or user-specific operation.
    // 2. Queues or sends the required notification by calling
    // `_notificationService.Queue` as part of the same business workflow.
    // 3. Queries or updates the `ServiceBookings`, `Invoices` data through Entity
    // Framework Core.
    // 4. Persists the validated entity changes to PostgreSQL only after all
    // preceding checks pass.
    // 5. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 201 with the created resource and a Location route that can retrieve
    // it.
    // - HTTP 404 when the requested record does not exist.
    // - HTTP 400 when submitted data or the current workflow state is invalid.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    // - HTTP 401 when the authenticated user cannot be resolved from the JWT
    // claims.
    //
    // Failure handling:
    // - Missing authenticated user claims produce HTTP 401 before protected data
    // is changed.
    [HttpPost("booking/{bookingId:guid}")]
    public async Task<ActionResult<ApiResponse<InvoiceResponse>>> CreateInvoice(
        Guid bookingId,
        [FromBody] CreateInvoiceRequest request
    )
    {
        // Resolve the authenticated user ID from JWT claims before performing an attributable or protected operation.
        var adminUserId = GetCurrentUserId();

        // Reject the request when the required identity or text value is missing or blank.
        if (string.IsNullOrWhiteSpace(adminUserId))
        {
            // Return HTTP 401 because the authenticated account could not be resolved.
            return UnauthorizedResponse();
        }

        // Load the required record and related navigation data from PostgreSQL through Entity Framework Core.
        var booking = await _context.ServiceBookings
            .Include(existingBooking => existingBooking.CustomerUser)
            .Include(existingBooking => existingBooking.Vehicle)
            .Include(existingBooking => existingBooking.BookingServiceItems)
            .Include(existingBooking => existingBooking.Invoice)
            .Include(existingBooking =>
                existingBooking.AdditionalRepairRecommendations
            )
                .ThenInclude(recommendation => recommendation.Items)
            .FirstOrDefaultAsync(existingBooking =>
                existingBooking.BookingId == bookingId
            );

        // Stop the workflow when the required record or value could not be found.
        if (booking is null)
        {
            // Return HTTP 404 using the controller's standardized not-found response.
            return NotFound(new ApiErrorResponse
            {
                Code = "BOOKING_NOT_FOUND",
                Message = "Booking not found.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Evaluate the next business or validation condition before continuing the workflow.
        if (booking.Status != BookingStatus.Completed)
        {
            // Return HTTP 400 with a safe explanation of the invalid request or workflow state.
            return BadRequest(new ApiErrorResponse
            {
                Code = "BOOKING_NOT_COMPLETED",
                Message = "An invoice can only be created for a completed booking.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Evaluate the next business or validation condition before continuing the workflow.
        if (booking.Invoice is not null)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return Conflict(new ApiErrorResponse
            {
                Code = "INVOICE_ALREADY_EXISTS",
                Message = "An invoice already exists for this booking.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Count unresolved repair recommendations because invoice creation must wait for every customer decision.
        var pendingRecommendationCount =
            booking.AdditionalRepairRecommendations.Count(recommendation =>
                recommendation.Status ==
                AdditionalRepairRecommendationStatus.PendingCustomerApproval
            );

        // Evaluate the next business or validation condition before continuing the workflow.
        if (pendingRecommendationCount > 0)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return Conflict(new ApiErrorResponse
            {
                Code = "PENDING_REPAIR_RECOMMENDATIONS",
                Message = "Invoice cannot be created while customer repair recommendations are still pending.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Collect only customer-approved repair recommendations so rejected or pending work is not invoiced.
        var approvedRecommendations =
            booking.AdditionalRepairRecommendations
                .Where(recommendation =>
                    recommendation.Status ==
                    AdditionalRepairRecommendationStatus.Approved
                )
                .ToList();

        // Sum the original booked service prices to establish the base invoice subtotal.
        var originalServiceSubtotal = booking.BookingServiceItems.Sum(
            item => item.BasePriceAtBooking
        );

        // Sum the approved additional repair line totals that must be added to the invoice.
        var approvedRepairSubtotal = approvedRecommendations
            .SelectMany(recommendation => recommendation.Items)
            .Sum(item => item.EstimatedLineTotal);

        // Combine the original service and approved-repair amounts, rounding to two currency decimals.
        var subtotal = Math.Round(
            originalServiceSubtotal + approvedRepairSubtotal,
            2,
            MidpointRounding.AwayFromZero
        );

        // Normalize the submitted tax amount to two currency decimals before calculating the invoice total.
        var taxAmount = Math.Round(
            request.TaxAmount,
            2,
            MidpointRounding.AwayFromZero
        );

        // Build a new `Invoice` from the validated values required by this workflow.
        var invoice = new Invoice
        {
            InvoiceNumber = await GenerateInvoiceNumberAsync(),
            BookingId = booking.BookingId,
            IssuedByUserId = adminUserId,
            Status = InvoiceStatus.Issued,
            CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant(),
            Subtotal = subtotal,
            TaxAmount = taxAmount,
            TotalAmount = subtotal + taxAmount,
            Notes = NormalizeOptionalValue(request.Notes),
            IssuedAt = DateTimeOffset.UtcNow
        };

        // Process each related record so the complete workflow is applied consistently.
        foreach (var bookingItem in booking.BookingServiceItems)
        {
            invoice.InvoiceLineItems.Add(new InvoiceLineItem
            {
                Description = bookingItem.ServiceNameSnapshot,
                Quantity = 1,
                UnitPrice = bookingItem.BasePriceAtBooking,
                LineTotal = bookingItem.BasePriceAtBooking
            });
        }

        // Process each related record so the complete workflow is applied consistently.
        foreach (var recommendation in approvedRecommendations)
        {
            // Process each related record so the complete workflow is applied consistently.
            foreach (var repairItem in recommendation.Items)
            {
                invoice.InvoiceLineItems.Add(
                    CreateAdditionalRepairInvoiceLineItem(repairItem)
                );
            }
        }

        // Register the newly created entity with Entity Framework so it is inserted during the next save.
        _context.Invoices.Add(invoice);

        // Queue the customer or staff notification through `_notificationService.Queue` as part of this workflow.
        _notificationService.Queue(
            booking.CustomerUserId,
            NotificationType.InvoiceIssued,
            "Invoice issued",
            $"Invoice {invoice.InvoiceNumber} for booking {booking.BookingReference} " +
            $"has been issued. Total: {invoice.CurrencyCode} {invoice.TotalAmount:0.00}.",
            NotificationRelatedEntityType.Invoice,
            invoice.InvoiceId
        );

        // Persist all validated pending entity changes to PostgreSQL.
        await _context.SaveChangesAsync();

        // Calculate or resolve `createdInvoice` for use by the remaining workflow steps.
        var createdInvoice = await GetInvoiceWithDetailsAsync(
            invoice.InvoiceId
        );

        // Map internal entities into API response DTOs so persistence-only data is not exposed.
        return CreatedAtAction(
            nameof(GetInvoice),
            new { invoiceId = invoice.InvoiceId },
            ApiResponse<InvoiceResponse>.SuccessResponse(
                ToResponse(createdInvoice!),
                "Invoice created successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Marks an unpaid invoice as paid through an administrator action and records
    // the payment method, reference, and payment timestamp.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - PUT /api/admin/invoices/{invoiceId:guid}/mark-paid
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - invoiceId (Guid): Unique identifier of the invoice being read or changed.
    // - request (MarkInvoicePaidRequest): Validated request DTO populated from the
    // submitted JSON request body.
    //
    // Process:
    // 1. Queries or updates the `Invoices` data through Entity Framework Core.
    //
    // Returns:
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    // - HTTP 404 when the requested record does not exist.
    //
    // Failure handling:
    // - Missing target records produce HTTP 404 through the controller's shared
    // not-found helper.
    [HttpPut("{invoiceId:guid}/mark-paid")]
    public async Task<ActionResult<ApiResponse<InvoiceResponse>>> MarkPaid(
        Guid invoiceId,
        [FromBody] MarkInvoicePaidRequest request
    )
    {
        // Load the required record and related navigation data from PostgreSQL through Entity Framework Core.
        var invoiceExists = await _context.Invoices
            .AsNoTracking()
            .AnyAsync(invoice => invoice.InvoiceId == invoiceId);

        // Evaluate the next business or validation condition before continuing the workflow.
        if (!invoiceExists)
        {
            // Return HTTP 404 using the controller's standardized not-found response.
            return InvoiceNotFoundResponse();
        }

        // Return HTTP 409 with a stable application code describing the conflicting state.
        return Conflict(new ApiErrorResponse
        {
            Code = "DIRECT_INVOICE_PAYMENT_NOT_ALLOWED",
            Message =
                "Invoices must be paid through a payment transaction. " +
                "Create a TEST_MANUAL payment attempt and complete it through the payment completion endpoint.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Retrieves the requested invoice and its related data, returning a controlled
    // not-found result when no matching record exists.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (2 call sites).
    //
    // Inputs:
    // - invoiceId (Guid): Unique identifier of the invoice being read or changed.
    //
    // Process:
    // 1. Queries or updates the `Invoices` data through Entity Framework Core.
    //
    // Returns:
    // - The value or operation result required by the calling endpoint.
    private async Task<Invoice?> GetInvoiceWithDetailsAsync(Guid invoiceId)
    {
        // Query or update the required records through Entity Framework Core.
        return await _context.Invoices
            .Include(invoice => invoice.Booking)
                .ThenInclude(booking => booking.CustomerUser)
            .Include(invoice => invoice.Booking)
                .ThenInclude(booking => booking.Vehicle)
            .Include(invoice => invoice.IssuedByUser)
            .Include(invoice => invoice.InvoiceLineItems)
            .FirstOrDefaultAsync(invoice =>
                invoice.InvoiceId == invoiceId
            );
    }

    // Purpose:
    // Generates the next invoice number in the application-required format while
    // reducing the risk of duplicate identifiers.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (1 call site).
    //
    // Process:
    // 1. Queries or updates the `Invoices` data through Entity Framework Core.
    //
    // Returns:
    // - The value or operation result required by the calling endpoint.
    private async Task<string> GenerateInvoiceNumberAsync()
    {
        string invoiceNumber;

        do
        {
            invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-" +
                            Guid.NewGuid()
                                .ToString("N")[..8]
                                .ToUpperInvariant();
        }
        // Query or update the required records through Entity Framework Core.
        while (await _context.Invoices.AnyAsync(invoice =>
            invoice.InvoiceNumber == invoiceNumber
        ));

        // Return the completed helper or endpoint result to the calling code.
        return invoiceNumber;
    }

    // Purpose:
    // Retrieves the requested invoice and its related data, returning a controlled
    // not-found result when no matching record exists.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (1 call site).
    //
    // Process:
    // 1. Performs the focused helper operation requested by the calling endpoint.
    //
    // Returns:
    // - The current Identity user ID, or null when the required claim is
    // unavailable.
    private string? GetCurrentUserId()
    {
        // Return the completed helper or endpoint result to the calling code.
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    // Purpose:
    // Builds a consistent API error response for the unauthorized condition so
    // every calling endpoint returns the same status, code, message, and trace
    // identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (1 call site).
    //
    // Process:
    // 1. Translates the supplied failure or error information into a stable HTTP
    // status and `ApiErrorResponse` payload.
    //
    // Returns:
    // - HTTP 401 when the authenticated user cannot be resolved from the JWT
    // claims.
    private UnauthorizedObjectResult UnauthorizedResponse()
    {
        // Return HTTP 401 because the authenticated account could not be resolved.
        return Unauthorized(new ApiErrorResponse
        {
            Code = "UNAUTHENTICATED",
            Message = "Authentication is required.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Builds a consistent API error response for the invoice not found condition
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
    private NotFoundObjectResult InvoiceNotFoundResponse()
    {
        // Return HTTP 404 using the controller's standardized not-found response.
        return NotFound(new ApiErrorResponse
        {
            Code = "INVOICE_NOT_FOUND",
            Message = "Invoice not found.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Creates a new invoice after applying validation, uniqueness, ownership, and
    // persistence rules relevant to the workflow.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (1 call site).
    //
    // Inputs:
    // - repairItem (AdditionalRepairRecommendationItem): Approved repair
    // recommendation item being converted into an invoice line or description.
    //
    // Process:
    // 1. Performs the focused helper operation requested by the calling endpoint.
    //
    // Returns:
    // - A newly constructed value used by the calling workflow.
    private static InvoiceLineItem CreateAdditionalRepairInvoiceLineItem(
        AdditionalRepairRecommendationItem repairItem
    )
    {
        // Calculate or resolve `quantityIsWholeNumber` for use by the remaining workflow steps.
        var quantityIsWholeNumber =
            repairItem.Quantity >= 1 &&
            repairItem.Quantity <= 1000 &&
            decimal.Truncate(repairItem.Quantity) == repairItem.Quantity;

        // Return the completed helper or endpoint result to the calling code.
        return new InvoiceLineItem
        {
            Description = BuildAdditionalRepairDescription(repairItem),
            Quantity = quantityIsWholeNumber
                ? decimal.ToInt32(repairItem.Quantity)
                : 1,
            UnitPrice = quantityIsWholeNumber
                ? repairItem.UnitEstimatedPrice
                : repairItem.EstimatedLineTotal,
            LineTotal = repairItem.EstimatedLineTotal
        };
    }

    // Purpose:
    // Builds the additional repair description used by the calling workflow from
    // the supplied domain data.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (1 call site).
    //
    // Inputs:
    // - repairItem (AdditionalRepairRecommendationItem): Approved repair
    // recommendation item being converted into an invoice line or description.
    //
    // Process:
    // 1. Performs the focused helper operation requested by the calling endpoint.
    //
    // Returns:
    // - A newly constructed value used by the calling workflow.
    private static string BuildAdditionalRepairDescription(
        AdditionalRepairRecommendationItem repairItem
    )
    {
        // Calculate or resolve `description` for use by the remaining workflow steps.
        var description =
            $"Additional repair - {repairItem.Description}";

        // Evaluate the next business or validation condition before continuing the workflow.
        if (decimal.Truncate(repairItem.Quantity) != repairItem.Quantity)
        {
            description += $" (Qty: {repairItem.Quantity:0.##})";
        }

        // Return the completed helper or endpoint result to the calling code.
        return description.Length <= 150
            ? description
            : description[..150];
    }

    // Purpose:
    // Normalizes optional user-entered text by trimming surrounding whitespace and
    // converting blank values to null before comparison or persistence.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (1 call site).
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
    // Other methods in this controller that reuse this helper (2 call sites).
    //
    // Inputs:
    // - invoice (Invoice): Invoice entity whose public fields and related records
    // will be mapped to the API response model.
    //
    // Process:
    // 1. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - A newly constructed value used by the calling workflow.
    private static InvoiceResponse ToResponse(Invoice invoice)
    {
        // Calculate or resolve `lineItems` for use by the remaining workflow steps.
        var lineItems = invoice.InvoiceLineItems
            .OrderBy(item => item.Description)
            .Select(item => new InvoiceLineItemResponse
            {
                InvoiceLineItemId = item.InvoiceLineItemId,
                Description = item.Description,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                LineTotal = item.LineTotal
            })
            .ToList();

        // Return the completed helper or endpoint result to the calling code.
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
            LineItems = lineItems
        };
    }
}
