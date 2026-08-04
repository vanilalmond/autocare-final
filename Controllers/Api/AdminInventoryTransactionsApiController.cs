using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.Inventory;
using AutoCare.Models.Enums;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller responsibility:
// Provides administrator-only endpoints for recording stock receipts, applying
// manual stock adjustments, and reviewing the transaction history of a service-
// centre inventory item. The controller delegates quantity validation and
// transactional inventory updates to IAdminInventoryManagementService and
// converts known business failures into consistent API errors.
//
// Security and design notes:
// - Every endpoint requires a JWT containing the Admin role.
// - Business rules remain in services or explicit workflow code; the controller
//   owns HTTP binding, response mapping, and safe error translation.
[ApiController]
[Route("api/admin/inventory")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Admin
)]
public class AdminInventoryTransactionsApiController : ControllerBase
{
    private readonly IAdminInventoryManagementService
        _inventoryManagementService;

    // Purpose:
    // Initializes AdminInventoryTransactionsApiController and stores the
    // dependencies required by its API request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when the controller is instantiated for an
    // incoming request.
    //
    // Inputs:
    // - inventoryManagementService (IAdminInventoryManagementService): Injected
    // application service that owns the related business workflow and data access.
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
    public AdminInventoryTransactionsApiController(
        IAdminInventoryManagementService inventoryManagementService
    )
    {
        // Store `inventoryManagementService` in `_inventoryManagementService` so later request handlers can reuse the injected dependency.
        _inventoryManagementService = inventoryManagementService;
    }

    // Purpose:
    // Records newly received stock for an existing service-centre inventory item
    // and increases its available quantity.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/admin/inventory/{inventoryId:guid}/stock-in
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - inventoryId (Guid): Unique identifier of the service-centre inventory
    // record.
    // - request (CreateInventoryStockInRequest): Validated request DTO populated
    // from the submitted JSON request body.
    //
    // Process:
    // 1. Resolves the authenticated administrator or user ID from JWT claims
    // before performing an attributable or user-specific operation.
    // 2. Delegates the stock in business operation to
    // `_inventoryManagementService.StockInAsync`, which owns the related domain
    // validation and persistence rules.
    // 3. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 201 when the requested resource or account is created successfully.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    // - HTTP 401 when the authenticated user cannot be resolved from the JWT
    // claims.
    //
    // Failure handling:
    // - A PostgreSQL constraint failure is mapped to a stable conflict response,
    // commonly for duplicate data.
    // - A concurrent update is converted into HTTP 409 so stale data is not
    // silently overwritten.
    // - A database save failure is converted into a controlled conflict response
    // without exposing persistence details.
    // - Missing authenticated user claims produce HTTP 401 before protected data
    // is changed.
    [HttpPost("{inventoryId:guid}/stock-in")]
    public async Task<
        ActionResult<ApiResponse<InventoryTransactionResponse>>
    > StockIn(
        Guid inventoryId,
        [FromBody] CreateInventoryStockInRequest request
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

        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the stock in workflow to `_inventoryManagementService.StockInAsync`, where the related business rules are enforced.
            var result = await _inventoryManagementService.StockInAsync(
                inventoryId,
                adminUserId,
                request,
                HttpContext.RequestAborted
            );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return InventoryFailureResponse(result.Failure);
            }

            // Return a generic server error for an unexpected failure that has no more specific mapping.
            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<InventoryTransactionResponse>.SuccessResponse(
                    AdminInventoryResponseMapper.ToTransactionResponse(
                        result.Data!
                    ),
                    "Stock-in transaction recorded successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Handle the PostgreSQL constraint violation explicitly and return a stable conflict code to the caller.
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "INVENTORY_STOCK_IN_CONFLICT",
                "Inventory changed while stock-in was being processed. Refresh and try again."
            );
        }
        // Handle a concurrent update as HTTP 409 so a stale request cannot silently overwrite newer data.
        catch (DbUpdateConcurrencyException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "INVENTORY_STOCK_IN_CONFLICT",
                "Inventory changed while stock-in was being processed. Refresh and try again."
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "INVENTORY_STOCK_IN_SAVE_FAILED",
                "The stock-in transaction could not be saved. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Applies a controlled positive or negative inventory adjustment and records
    // the reason for the quantity change.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/admin/inventory/{inventoryId:guid}/adjustment
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - inventoryId (Guid): Unique identifier of the service-centre inventory
    // record.
    // - request (CreateInventoryAdjustmentRequest): Validated request DTO
    // populated from the submitted JSON request body.
    //
    // Process:
    // 1. Resolves the authenticated administrator or user ID from JWT claims
    // before performing an attributable or user-specific operation.
    // 2. Delegates the adjust business operation to
    // `_inventoryManagementService.AdjustAsync`, which owns the related domain
    // validation and persistence rules.
    // 3. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 201 when the requested resource or account is created successfully.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    // - HTTP 401 when the authenticated user cannot be resolved from the JWT
    // claims.
    //
    // Failure handling:
    // - A PostgreSQL constraint failure is mapped to a stable conflict response,
    // commonly for duplicate data.
    // - A concurrent update is converted into HTTP 409 so stale data is not
    // silently overwritten.
    // - A database save failure is converted into a controlled conflict response
    // without exposing persistence details.
    // - Missing authenticated user claims produce HTTP 401 before protected data
    // is changed.
    [HttpPost("{inventoryId:guid}/adjustment")]
    public async Task<
        ActionResult<ApiResponse<InventoryTransactionResponse>>
    > AdjustStock(
        Guid inventoryId,
        [FromBody] CreateInventoryAdjustmentRequest request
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

        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the adjust workflow to `_inventoryManagementService.AdjustAsync`, where the related business rules are enforced.
            var result = await _inventoryManagementService.AdjustAsync(
                inventoryId,
                adminUserId,
                request,
                HttpContext.RequestAborted
            );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return InventoryFailureResponse(result.Failure);
            }

            // Return a generic server error for an unexpected failure that has no more specific mapping.
            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<InventoryTransactionResponse>.SuccessResponse(
                    AdminInventoryResponseMapper.ToTransactionResponse(
                        result.Data!
                    ),
                    "Inventory adjustment recorded successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Handle the PostgreSQL constraint violation explicitly and return a stable conflict code to the caller.
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "INVENTORY_ADJUSTMENT_CONFLICT",
                "Inventory changed while this request was being processed. Refresh and try again."
            );
        }
        // Handle a concurrent update as HTTP 409 so a stale request cannot silently overwrite newer data.
        catch (DbUpdateConcurrencyException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "INVENTORY_ADJUSTMENT_CONFLICT",
                "Inventory changed while this request was being processed. Refresh and try again."
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "INVENTORY_ADJUSTMENT_SAVE_FAILED",
                "The inventory adjustment could not be saved. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Retrieves the auditable transaction history for one inventory item with
    // pagination.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/inventory/{inventoryId:guid}/transactions
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - inventoryId (Guid): Unique identifier of the service-centre inventory
    // record.
    // - transactionType (InventoryTransactionType?): Value supplied to the
    // operation as `transactionType`.
    // - from (DateTimeOffset?): Value supplied to the operation as `from`.
    // - to (DateTimeOffset?): Value supplied to the operation as `to`.
    // - pageNumber (int): One-based page number requested by the API caller.
    // - pageSize (int): Maximum number of records to include in the returned page.
    //
    // Process:
    // 1. Delegates the get transactions business operation to
    // `_inventoryManagementService.GetTransactionsAsync`, which owns the related
    // domain validation and persistence rules.
    // 2. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    //
    // Failure handling:
    // - Expected business-rule failures are translated by a shared response-
    // mapping helper.
    [HttpGet("{inventoryId:guid}/transactions")]
    public async Task<
        ActionResult<ApiResponse<PagedResult<InventoryTransactionResponse>>>
    > GetTransactions(
        Guid inventoryId,
        [FromQuery] InventoryTransactionType? transactionType = null,
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20
    )
    {
        // Delegate the get transactions workflow to `_inventoryManagementService.GetTransactionsAsync`, where the related business rules are enforced.
        var pageResult = await _inventoryManagementService
            .GetTransactionsAsync(
                inventoryId,
                transactionType,
                from,
                to,
                pageNumber,
                pageSize,
                HttpContext.RequestAborted
            );

        // Evaluate the next business or validation condition before continuing the workflow.
        if (!pageResult.Succeeded)
        {
            // Return the completed helper or endpoint result to the calling code.
            return InventoryFailureResponse(pageResult.Failure);
        }

        // Calculate or resolve `page` for use by the remaining workflow steps.
        var page = pageResult.Data!;

        // Build a new `PagedResult<InventoryTransactionResponse>` from the validated values required by this workflow.
        var result = new PagedResult<InventoryTransactionResponse>
        {
            Items = page.Items
                .Select(AdminInventoryResponseMapper.ToTransactionResponse)
                .ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        };

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<PagedResult<InventoryTransactionResponse>>
                .SuccessResponse(
                    result,
                    "Inventory transactions retrieved successfully.",
                    HttpContext.TraceIdentifier
                )
        );
    }

    // Purpose:
    // Builds a consistent API error response for the inventory failure condition
    // so every calling endpoint returns the same status, code, message, and trace
    // identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (3 call sites).
    //
    // Inputs:
    // - failure (AdminInventoryFailure): Service-layer failure value describing
    // why the requested business operation did not succeed.
    //
    // Process:
    // 1. Translates the supplied failure or error information into a stable HTTP
    // status and `ApiErrorResponse` payload.
    //
    // Returns:
    // - HTTP 500 when an unexpected internal state prevents the workflow from
    // completing safely.
    // - HTTP 400 when submitted data or the current workflow state is invalid.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    // - HTTP 404 when the requested record does not exist.
    //
    // Failure handling:
    // - Missing target records produce HTTP 404 through the controller's shared
    // not-found helper.
    private ObjectResult InventoryFailureResponse(
        AdminInventoryFailure failure
    )
    {
        // Return the completed helper or endpoint result to the calling code.
        return failure switch
        {
            // Map the `InventoryNotFound` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.InventoryNotFound =>
                InventoryNotFoundResponse(),

            // Map the `InvalidStockInQuantity` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.InvalidStockInQuantity =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_STOCK_IN_QUANTITY",
                    Message = "Stock-in quantity must be greater than zero.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `InvalidAdjustment` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.InvalidAdjustment =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_INVENTORY_ADJUSTMENT",
                    Message = "Inventory adjustment cannot be zero or produce an invalid stock quantity.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `QuantityBelowReservedStock` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.QuantityBelowReservedStock =>
                ConflictResponse(
                    "QUANTITY_BELOW_RESERVED_STOCK",
                    "This adjustment would reduce stock below the reserved quantity."
                ),

            // Map the `ServiceCentreInactive` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.ServiceCentreInactive =>
                ConflictResponse(
                    "SERVICE_CENTRE_INACTIVE",
                    "Stock cannot be added to an inactive service centre."
                ),

            // Map the `PartInactive` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.PartInactive =>
                ConflictResponse(
                    "PART_INACTIVE",
                    "Stock cannot be added for an inactive part."
                ),

            // Map the `InvalidTransactionDateRange` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.InvalidTransactionDateRange =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_TRANSACTION_DATE_RANGE",
                    Message = "The from date must be earlier than or equal to the to date.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "INVENTORY_TRANSACTION_OPERATION_FAILED",
                    Message = "The inventory transaction operation could not be completed.",
                    TraceId = HttpContext.TraceIdentifier
                }
            )
        };
    }

    // Purpose:
    // Retrieves the requested inventory transaction and its related data,
    // returning a controlled not-found result when no matching record exists.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (2 call sites).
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
    // Other methods in this controller that reuse this helper (2 call sites).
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
    // Builds a consistent API error response for the inventory not found condition
    // so every calling endpoint returns the same status, code, message, and trace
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
    // - HTTP 404 when the requested record does not exist.
    private NotFoundObjectResult InventoryNotFoundResponse()
    {
        // Return HTTP 404 using the controller's standardized not-found response.
        return NotFound(new ApiErrorResponse
        {
            Code = "SERVICE_CENTRE_INVENTORY_NOT_FOUND",
            Message = "Service centre inventory item not found.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Builds a consistent API error response for the conflict condition so every
    // calling endpoint returns the same status, code, message, and trace
    // identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (9 call sites).
    //
    // Inputs:
    // - code (string): Stable machine-readable error code returned to the
    // frontend.
    // - message (string): Safe user-facing error message returned with the
    // response.
    //
    // Process:
    // 1. Translates the supplied failure or error information into a stable HTTP
    // status and `ApiErrorResponse` payload.
    //
    // Returns:
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    private ConflictObjectResult ConflictResponse(
        string code,
        string message
    )
    {
        // Return HTTP 409 with a stable application code describing the conflicting state.
        return Conflict(new ApiErrorResponse
        {
            Code = code,
            Message = message,
            TraceId = HttpContext.TraceIdentifier
        });
    }
}
