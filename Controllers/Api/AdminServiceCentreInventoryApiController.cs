using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.Inventory;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller responsibility:
// Provides administrator-only endpoints for viewing and maintaining the parts
// inventory held by each service centre. Administrators can list stock, add a
// catalogue part to a centre, and change the available quantity while preserving
// an auditable inventory transaction history.
//
// Security and design notes:
// - Every endpoint requires a JWT containing the Admin role.
// - Business rules remain in services or explicit workflow code; the controller
//   owns HTTP binding, response mapping, and safe error translation.
[ApiController]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Admin
)]
public class AdminServiceCentreInventoryApiController : ControllerBase
{
    private readonly IAdminInventoryManagementService
        _inventoryManagementService;

    // Purpose:
    // Initializes AdminServiceCentreInventoryApiController and stores the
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
    public AdminServiceCentreInventoryApiController(
        IAdminInventoryManagementService inventoryManagementService
    )
    {
        // Store `inventoryManagementService` in `_inventoryManagementService` so later request handlers can reuse the injected dependency.
        _inventoryManagementService = inventoryManagementService;
    }

    // Purpose:
    // Retrieves the current part inventory for a selected service centre with
    // optional search and low-stock filtering.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/service-centres/{serviceCentreId:guid}/inventory
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - serviceCentreId (Guid): Unique identifier of the service centre that
    // scopes the operation.
    // - lowStockOnly (bool?): Optional flag that limits results to inventory at or
    // below the configured reorder level.
    // - partIsActive (bool?): Value supplied to the operation as `partIsActive`.
    // - pageNumber (int): One-based page number requested by the API caller.
    // - pageSize (int): Maximum number of records to include in the returned page.
    //
    // Process:
    // 1. Delegates the get service centre inventory business operation to
    // `_inventoryManagementService.GetServiceCentreInventoryAsync`, which owns the
    // related domain validation and persistence rules.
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
    [HttpGet("api/admin/service-centres/{serviceCentreId:guid}/inventory")]
    public async Task<
        ActionResult<
            ApiResponse<PagedResult<ServiceCentreInventoryResponse>>
        >
    > GetServiceCentreInventory(
        Guid serviceCentreId,
        [FromQuery] bool? lowStockOnly = null,
        [FromQuery] bool? partIsActive = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10
    )
    {
        // Delegate the get service centre inventory workflow to `_inventoryManagementService.GetServiceCentreInventoryAsync`, where the related business rules are enforced.
        var pageResult = await _inventoryManagementService
            .GetServiceCentreInventoryAsync(
                serviceCentreId,
                lowStockOnly,
                partIsActive,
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

        // Build a new `PagedResult<ServiceCentreInventoryResponse>` from the validated values required by this workflow.
        var result = new PagedResult<ServiceCentreInventoryResponse>
        {
            Items = page.Items
                .Select(AdminInventoryResponseMapper.ToInventoryResponse)
                .ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        };

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<
                PagedResult<ServiceCentreInventoryResponse>
            >.SuccessResponse(
                result,
                "Service centre inventory retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Adds a master-catalogue part to a service centre and optionally records its
    // opening stock quantity.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/admin/service-centres/{serviceCentreId:guid}/inventory
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - serviceCentreId (Guid): Unique identifier of the service centre that
    // scopes the operation.
    // - request (CreateServiceCentreInventoryRequest): Validated request DTO
    // populated from the submitted JSON request body.
    //
    // Process:
    // 1. Resolves the authenticated administrator or user ID from JWT claims
    // before performing an attributable or user-specific operation.
    // 2. Delegates the add inventory item business operation to
    // `_inventoryManagementService.AddInventoryItemAsync`, which owns the related
    // domain validation and persistence rules.
    // 3. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 201 with the created resource and a Location route that can retrieve
    // it.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    // - HTTP 401 when the authenticated user cannot be resolved from the JWT
    // claims.
    //
    // Failure handling:
    // - A PostgreSQL constraint failure is mapped to a stable conflict response,
    // commonly for duplicate data.
    // - A PostgreSQL constraint failure is mapped to a stable conflict response,
    // commonly for duplicate data.
    // - A database save failure is converted into a controlled conflict response
    // without exposing persistence details.
    // - Missing authenticated user claims produce HTTP 401 before protected data
    // is changed.
    [HttpPost("api/admin/service-centres/{serviceCentreId:guid}/inventory")]
    public async Task<
        ActionResult<ApiResponse<ServiceCentreInventoryResponse>>
    > AddInventoryItem(
        Guid serviceCentreId,
        [FromBody] CreateServiceCentreInventoryRequest request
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
            // Delegate the add inventory item workflow to `_inventoryManagementService.AddInventoryItemAsync`, where the related business rules are enforced.
            var result = await _inventoryManagementService
                .AddInventoryItemAsync(
                    serviceCentreId,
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

            // Return HTTP 201 and include a route that can retrieve the newly created resource.
            return CreatedAtAction(
                nameof(GetServiceCentreInventory),
                new { serviceCentreId },
                ApiResponse<ServiceCentreInventoryResponse>
                    .SuccessResponse(
                        AdminInventoryResponseMapper.ToInventoryResponse(
                            result.Data!
                        ),
                        "Inventory item created successfully.",
                        HttpContext.TraceIdentifier
                    )
            );
        }
        // Handle the PostgreSQL constraint violation explicitly and return a stable conflict code to the caller.
        catch (PostgresException exception)
            when (exception.SqlState == "23505")
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "SERVICE_CENTRE_INVENTORY_ALREADY_EXISTS",
                "This part already exists in the selected service centre inventory."
            );
        }
        // Handle the PostgreSQL constraint violation explicitly and return a stable conflict code to the caller.
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "INVENTORY_CREATE_CONFLICT",
                "Inventory changed while this request was being processed. Refresh and try again."
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "INVENTORY_CREATE_SAVE_FAILED",
                "The inventory item could not be created. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Changes the available quantity of an existing service-centre inventory item
    // and records the administrator adjustment as a transaction.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - PUT /api/admin/inventory/{inventoryId:guid}/quantity
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - inventoryId (Guid): Unique identifier of the service-centre inventory
    // record.
    // - request (UpdateInventoryQuantityRequest): Validated request DTO populated
    // from the submitted JSON request body.
    //
    // Process:
    // 1. Resolves the authenticated administrator or user ID from JWT claims
    // before performing an attributable or user-specific operation.
    // 2. Delegates the get inventory item business operation to
    // `_inventoryManagementService.GetInventoryItemAsync`, which owns the related
    // domain validation and persistence rules.
    // 3. Delegates the adjust business operation to
    // `_inventoryManagementService.AdjustAsync`, which owns the related domain
    // validation and persistence rules.
    // 4. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    // - HTTP 401 when the authenticated user cannot be resolved from the JWT
    // claims.
    // - HTTP 404 when the requested record does not exist.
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
    [HttpPut("api/admin/inventory/{inventoryId:guid}/quantity")]
    public async Task<
        ActionResult<ApiResponse<ServiceCentreInventoryResponse>>
    > UpdateInventoryQuantity(
        Guid inventoryId,
        [FromBody] UpdateInventoryQuantityRequest request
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

        // Delegate the get inventory item workflow to `_inventoryManagementService.GetInventoryItemAsync`, where the related business rules are enforced.
        var inventory = await _inventoryManagementService
            .GetInventoryItemAsync(
                inventoryId,
                HttpContext.RequestAborted
            );

        // Stop the workflow when the required record or value could not be found.
        if (inventory is null)
        {
            // Return HTTP 404 using the controller's standardized not-found response.
            return InventoryNotFoundResponse();
        }

        // Calculate or resolve `quantityChange` for use by the remaining workflow steps.
        var quantityChange =
            request.QuantityInStock - inventory.QuantityInStock;

        // Evaluate the next business or validation condition before continuing the workflow.
        if (quantityChange == 0)
        {
            // Return HTTP 200 with the requested or updated data and the current trace identifier.
            return Ok(
                ApiResponse<ServiceCentreInventoryResponse>
                    .SuccessResponse(
                        AdminInventoryResponseMapper.ToInventoryResponse(
                            inventory
                        ),
                        "Inventory quantity is already up to date.",
                        HttpContext.TraceIdentifier
                    )
            );
        }

        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the adjust workflow to `_inventoryManagementService.AdjustAsync`, where the related business rules are enforced.
            var adjustmentResult = await _inventoryManagementService
                .AdjustAsync(
                    inventoryId,
                    adminUserId,
                    new CreateInventoryAdjustmentRequest
                    {
                        QuantityChange = quantityChange,
                        Notes =
                            "Quantity updated through the legacy absolute-quantity endpoint."
                    },
                    HttpContext.RequestAborted
                );

            // Evaluate the next business or validation condition before continuing the workflow.
            if (!adjustmentResult.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return InventoryFailureResponse(
                    adjustmentResult.Failure
                );
            }

            // Delegate the get inventory item workflow to `_inventoryManagementService.GetInventoryItemAsync`, where the related business rules are enforced.
            var updatedInventory = await _inventoryManagementService
                .GetInventoryItemAsync(
                    inventoryId,
                    HttpContext.RequestAborted
                );

            // Stop the workflow when the required record or value could not be found.
            if (updatedInventory is null)
            {
                // Return HTTP 404 using the controller's standardized not-found response.
                return InventoryNotFoundResponse();
            }

            // Return HTTP 200 with the requested or updated data and the current trace identifier.
            return Ok(
                ApiResponse<ServiceCentreInventoryResponse>
                    .SuccessResponse(
                        AdminInventoryResponseMapper.ToInventoryResponse(
                            updatedInventory
                        ),
                        "Inventory quantity adjusted successfully. An audit transaction was created.",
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
    // - HTTP 404 when the requested record does not exist.
    // - HTTP 400 when submitted data or the current workflow state is invalid.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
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
            // Map the `ServiceCentreNotFound` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.ServiceCentreNotFound =>
                NotFound(new ApiErrorResponse
                {
                    Code = "SERVICE_CENTRE_NOT_FOUND",
                    Message = "Service centre not found.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `PartNotFound` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.PartNotFound =>
                NotFound(new ApiErrorResponse
                {
                    Code = "PART_NOT_FOUND",
                    Message = "Part not found.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `InventoryNotFound` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.InventoryNotFound =>
                InventoryNotFoundResponse(),

            // Map the `PartRequired` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.PartRequired =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "PART_REQUIRED",
                    Message = "A part must be selected.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `ServiceCentreInactive` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.ServiceCentreInactive =>
                ConflictResponse(
                    "SERVICE_CENTRE_INACTIVE",
                    "Inventory cannot be changed for an inactive service centre."
                ),

            // Map the `PartInactive` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.PartInactive =>
                ConflictResponse(
                    "PART_INACTIVE",
                    "Inventory cannot be created or stocked for an inactive part."
                ),

            // Map the `InventoryAlreadyExists` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.InventoryAlreadyExists =>
                ConflictResponse(
                    "SERVICE_CENTRE_INVENTORY_ALREADY_EXISTS",
                    "This part already exists in the selected service centre inventory."
                ),

            // Map the `InvalidAdjustment` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.InvalidAdjustment =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_INVENTORY_ADJUSTMENT",
                    Message = "This adjustment produces an invalid stock quantity.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `QuantityBelowReservedStock` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.QuantityBelowReservedStock =>
                ConflictResponse(
                    "QUANTITY_BELOW_RESERVED_STOCK",
                    "Quantity in stock cannot be lower than the reserved quantity."
                ),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "INVENTORY_OPERATION_FAILED",
                    Message = "The inventory operation could not be completed.",
                    TraceId = HttpContext.TraceIdentifier
                }
            )
        };
    }

    // Purpose:
    // Retrieves the requested service-centre inventory item and its related data,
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
    // Other methods in this controller that reuse this helper (3 call sites).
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
    // Other methods in this controller that reuse this helper (10 call sites).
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
