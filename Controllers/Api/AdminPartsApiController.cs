using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.Parts;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AutoCare.Controllers.Api;

// Controller responsibility:
// Provides administrator-only endpoints for managing AutoCare's master parts
// catalogue. Administrators can search and page through parts, retrieve one
// part, create or update catalogue details, and activate or deactivate a part
// without deleting historical references.
//
// Security and design notes:
// - Every endpoint requires a JWT containing the Admin role.
// - Business rules remain in services or explicit workflow code; the controller
//   owns HTTP binding, response mapping, and safe error translation.
[ApiController]
[Route("api/admin/parts")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Admin
)]
public class AdminPartsApiController : ControllerBase
{
    private readonly IAdminInventoryManagementService
        _inventoryManagementService;

    // Purpose:
    // Initializes AdminPartsApiController and stores the dependencies required by
    // its API request handlers.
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
    public AdminPartsApiController(
        IAdminInventoryManagementService inventoryManagementService
    )
    {
        // Store `inventoryManagementService` in `_inventoryManagementService` so later request handlers can reuse the injected dependency.
        _inventoryManagementService = inventoryManagementService;
    }

    // Purpose:
    // Retrieves parts required by the administration workflow and maps the stored
    // data into API response models.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/parts
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - search (string?): Optional free-text filter applied to the relevant name,
    // code, number, or identifier fields.
    // - isActive (bool?): Optional active-state filter; when omitted, both active
    // and inactive records can be included.
    // - pageNumber (int): One-based page number requested by the API caller.
    // - pageSize (int): Maximum number of records to include in the returned page.
    //
    // Process:
    // 1. Delegates the get parts business operation to
    // `_inventoryManagementService.GetPartsAsync`, which owns the related domain
    // validation and persistence rules.
    // 2. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<PartResponse>>>>
        GetParts(
            [FromQuery] string? search = null,
            [FromQuery] bool? isActive = null,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10
        )
    {
        // Delegate the get parts workflow to `_inventoryManagementService.GetPartsAsync`, where the related business rules are enforced.
        var page = await _inventoryManagementService.GetPartsAsync(
            search,
            isActive,
            pageNumber,
            pageSize,
            HttpContext.RequestAborted
        );

        // Build a new `PagedResult<PartResponse>` from the validated values required by this workflow.
        var result = new PagedResult<PartResponse>
        {
            Items = page.Items
                .Select(AdminInventoryResponseMapper.ToPartResponse)
                .ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        };

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<PagedResult<PartResponse>>.SuccessResponse(
                result,
                "Parts retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves the requested part and its related data, returning a controlled
    // not-found result when no matching record exists.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/parts/{partId:guid}
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - partId (Guid): Unique identifier of the master-catalogue part.
    //
    // Process:
    // 1. Delegates the get part business operation to
    // `_inventoryManagementService.GetPartAsync`, which owns the related domain
    // validation and persistence rules.
    // 2. Maps internal entities into dedicated response DTOs before returning data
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
    [HttpGet("{partId:guid}")]
    public async Task<ActionResult<ApiResponse<PartResponse>>> GetPart(
        Guid partId
    )
    {
        // Delegate the get part workflow to `_inventoryManagementService.GetPartAsync`, where the related business rules are enforced.
        var part = await _inventoryManagementService.GetPartAsync(
            partId,
            HttpContext.RequestAborted
        );

        // Stop the workflow when the required record or value could not be found.
        if (part is null)
        {
            // Return HTTP 404 using the controller's standardized not-found response.
            return PartNotFoundResponse();
        }

        // Map internal entities into API response DTOs so persistence-only data is not exposed.
        return Ok(
            ApiResponse<PartResponse>.SuccessResponse(
                AdminInventoryResponseMapper.ToPartResponse(part),
                "Part retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Creates a new part after applying validation, uniqueness, ownership, and
    // persistence rules relevant to the workflow.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/admin/parts
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - request (CreatePartRequest): Validated request DTO populated from the
    // submitted JSON request body.
    //
    // Process:
    // 1. Delegates the create part business operation to
    // `_inventoryManagementService.CreatePartAsync`, which owns the related domain
    // validation and persistence rules.
    // 2. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 201 with the created resource and a Location route that can retrieve
    // it.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    //
    // Failure handling:
    // - A PostgreSQL constraint failure is mapped to a stable conflict response,
    // commonly for duplicate data.
    // - A database save failure is converted into a controlled conflict response
    // without exposing persistence details.
    // - Expected business-rule failures are translated by a shared response-
    // mapping helper.
    [HttpPost]
    public async Task<ActionResult<ApiResponse<PartResponse>>> CreatePart(
        [FromBody] CreatePartRequest request
    )
    {
        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the create part workflow to `_inventoryManagementService.CreatePartAsync`, where the related business rules are enforced.
            var result = await _inventoryManagementService.CreatePartAsync(
                request,
                HttpContext.RequestAborted
            );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return PartOperationFailureResponse(result.Failure);
            }

            // Return HTTP 201 and include a route that can retrieve the newly created resource.
            return CreatedAtAction(
                nameof(GetPart),
                new { partId = result.Data!.PartId },
                ApiResponse<PartResponse>.SuccessResponse(
                    AdminInventoryResponseMapper.ToPartResponse(
                        result.Data
                    ),
                    "Part created successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Handle the PostgreSQL constraint violation explicitly and return a stable conflict code to the caller.
        catch (PostgresException exception)
            when (exception.SqlState == "23505")
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return Conflict(new ApiErrorResponse
            {
                Code = "PART_NUMBER_ALREADY_EXISTS",
                Message =
                    "A part with the same part number already exists.",
                TraceId = HttpContext.TraceIdentifier
            });
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "PART_CREATE_SAVE_FAILED",
                "The part could not be created. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Updates the selected part after validating the submitted values and the
    // record's current state.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - PUT /api/admin/parts/{partId:guid}
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - partId (Guid): Unique identifier of the master-catalogue part.
    // - request (UpdatePartRequest): Validated request DTO populated from the
    // submitted JSON request body.
    //
    // Process:
    // 1. Delegates the update part business operation to
    // `_inventoryManagementService.UpdatePartAsync`, which owns the related domain
    // validation and persistence rules.
    // 2. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    //
    // Failure handling:
    // - A PostgreSQL constraint failure is mapped to a stable conflict response,
    // commonly for duplicate data.
    // - A concurrent update is converted into HTTP 409 so stale data is not
    // silently overwritten.
    // - A database save failure is converted into a controlled conflict response
    // without exposing persistence details.
    // - Expected business-rule failures are translated by a shared response-
    // mapping helper.
    [HttpPut("{partId:guid}")]
    public async Task<ActionResult<ApiResponse<PartResponse>>> UpdatePart(
        Guid partId,
        [FromBody] UpdatePartRequest request
    )
    {
        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the update part workflow to `_inventoryManagementService.UpdatePartAsync`, where the related business rules are enforced.
            var result = await _inventoryManagementService.UpdatePartAsync(
                partId,
                request,
                HttpContext.RequestAborted
            );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return PartOperationFailureResponse(result.Failure);
            }

            // Return HTTP 200 with the requested or updated data and the current trace identifier.
            return Ok(
                ApiResponse<PartResponse>.SuccessResponse(
                    AdminInventoryResponseMapper.ToPartResponse(
                        result.Data!
                    ),
                    "Part updated successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Handle the PostgreSQL constraint violation explicitly and return a stable conflict code to the caller.
        catch (PostgresException exception)
            when (exception.SqlState == "23505")
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return Conflict(new ApiErrorResponse
            {
                Code = "PART_NUMBER_ALREADY_EXISTS",
                Message =
                    "A part with the same part number already exists.",
                TraceId = HttpContext.TraceIdentifier
            });
        }
        // Handle a concurrent update as HTTP 409 so a stale request cannot silently overwrite newer data.
        catch (DbUpdateConcurrencyException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "PART_UPDATE_CONFLICT",
                "The part changed while this request was being processed. Refresh and try again."
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "PART_UPDATE_SAVE_FAILED",
                "The part could not be updated. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Updates the selected part after validating the submitted values and the
    // record's current state.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - PUT /api/admin/parts/{partId:guid}/status
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - partId (Guid): Unique identifier of the master-catalogue part.
    // - request (UpdatePartStatusRequest): Validated request DTO populated from
    // the submitted JSON request body.
    //
    // Process:
    // 1. Delegates the update part status business operation to
    // `_inventoryManagementService.UpdatePartStatusAsync`, which owns the related
    // domain validation and persistence rules.
    // 2. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    //
    // Failure handling:
    // - A concurrent update is converted into HTTP 409 so stale data is not
    // silently overwritten.
    // - A database save failure is converted into a controlled conflict response
    // without exposing persistence details.
    // - Expected business-rule failures are translated by a shared response-
    // mapping helper.
    [HttpPut("{partId:guid}/status")]
    public async Task<ActionResult<ApiResponse<PartResponse>>>
        UpdatePartStatus(
            Guid partId,
            [FromBody] UpdatePartStatusRequest request
        )
    {
        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the update part status workflow to `_inventoryManagementService.UpdatePartStatusAsync`, where the related business rules are enforced.
            var result = await _inventoryManagementService
                .UpdatePartStatusAsync(
                    partId,
                    request,
                    HttpContext.RequestAborted
                );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return PartOperationFailureResponse(result.Failure);
            }

            // Return HTTP 200 with the requested or updated data and the current trace identifier.
            return Ok(
                ApiResponse<PartResponse>.SuccessResponse(
                    AdminInventoryResponseMapper.ToPartResponse(
                        result.Data!
                    ),
                    result.Data!.IsActive
                        ? "Part activated successfully."
                        : "Part deactivated successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Handle a concurrent update as HTTP 409 so a stale request cannot silently overwrite newer data.
        catch (DbUpdateConcurrencyException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "PART_STATUS_CONFLICT",
                "The part changed while this request was being processed. Refresh and try again."
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "PART_STATUS_SAVE_FAILED",
                "The part status could not be updated. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Builds a consistent API error response for the part operation failure
    // condition so every calling endpoint returns the same status, code, message,
    // and trace identifier.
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
    private ObjectResult PartOperationFailureResponse(
        AdminInventoryFailure failure
    )
    {
        // Return the completed helper or endpoint result to the calling code.
        return failure switch
        {
            // Map the `InvalidPartDetails` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.InvalidPartDetails =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_PART_DETAILS",
                    Message =
                        "Part number and name must contain valid values. Unit price and reorder level cannot be negative.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `PartNumberAlreadyExists` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.PartNumberAlreadyExists =>
                Conflict(new ApiErrorResponse
                {
                    Code = "PART_NUMBER_ALREADY_EXISTS",
                    Message =
                        "A part with the same part number already exists.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `PartNotFound` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.PartNotFound =>
                PartNotFoundResponse(),

            // Map the `PartStatusRequired` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminInventoryFailure.PartStatusRequired =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "PART_STATUS_REQUIRED",
                    Message = "Specify whether the part is active.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "PART_OPERATION_FAILED",
                    Message = "The part operation could not be completed.",
                    TraceId = HttpContext.TraceIdentifier
                }
            )
        };
    }

    // Purpose:
    // Builds a consistent API error response for the part not found condition so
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
    // - HTTP 404 when the requested record does not exist.
    private NotFoundObjectResult PartNotFoundResponse()
    {
        // Return HTTP 404 using the controller's standardized not-found response.
        return NotFound(new ApiErrorResponse
        {
            Code = "PART_NOT_FOUND",
            Message = "Part not found.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Builds a consistent API error response for the conflict condition so every
    // calling endpoint returns the same status, code, message, and trace
    // identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (5 call sites).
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
