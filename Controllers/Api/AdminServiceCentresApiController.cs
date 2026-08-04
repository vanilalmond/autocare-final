using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.ServiceCentres;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AutoCare.Controllers.Api;

// Controller responsibility:
// Provides administrator-only endpoints for maintaining the service-centre
// directory. Administrators can search and page through centres, retrieve
// details, create or update centres, and activate or deactivate a centre while
// respecting uniqueness and operational constraints.
//
// Security and design notes:
// - Every endpoint requires a JWT containing the Admin role.
// - Business rules remain in services or explicit workflow code; the controller
//   owns HTTP binding, response mapping, and safe error translation.
[ApiController]
[Route("api/admin/service-centres")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Admin
)]
public class AdminServiceCentresApiController : ControllerBase
{
    private readonly IAdminServiceCentreManagementService
        _serviceCentreManagementService;

    // Purpose:
    // Initializes AdminServiceCentresApiController and stores the dependencies
    // required by its API request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when the controller is instantiated for an
    // incoming request.
    //
    // Inputs:
    // - serviceCentreManagementService (IAdminServiceCentreManagementService):
    // Injected application service that owns the related business workflow and
    // data access.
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
    public AdminServiceCentresApiController(
        IAdminServiceCentreManagementService serviceCentreManagementService
    )
    {
        // Store `serviceCentreManagementService` in `_serviceCentreManagementService` so later request handlers can reuse the injected dependency.
        _serviceCentreManagementService = serviceCentreManagementService;
    }

    // Purpose:
    // Retrieves service centres required by the administration workflow and maps
    // the stored data into API response models.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/service-centres
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - isActive (bool?): Optional active-state filter; when omitted, both active
    // and inactive records can be included.
    // - pageNumber (int): One-based page number requested by the API caller.
    // - pageSize (int): Maximum number of records to include in the returned page.
    //
    // Process:
    // 1. Delegates the get service centres business operation to
    // `_serviceCentreManagementService.GetServiceCentresAsync`, which owns the
    // related domain validation and persistence rules.
    // 2. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    [HttpGet]
    public async Task<
        ActionResult<ApiResponse<PagedResult<ServiceCentreResponse>>>
    > GetServiceCentres(
        [FromQuery] bool? isActive = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10
    )
    {
        // Delegate the get service centres workflow to `_serviceCentreManagementService.GetServiceCentresAsync`, where the related business rules are enforced.
        var page = await _serviceCentreManagementService
            .GetServiceCentresAsync(
                isActive,
                pageNumber,
                pageSize,
                HttpContext.RequestAborted
            );

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<PagedResult<ServiceCentreResponse>>
                .SuccessResponse(
                    new PagedResult<ServiceCentreResponse>
                    {
                        Items = page.Items
                            .Select(
                                AdminServiceCentreResponseMapper
                                    .ToServiceCentreResponse
                            )
                            .ToList(),
                        PageNumber = page.PageNumber,
                        PageSize = page.PageSize,
                        TotalCount = page.TotalCount
                    },
                    "Service centres retrieved successfully.",
                    HttpContext.TraceIdentifier
                )
        );
    }

    // Purpose:
    // Retrieves the requested service centre and its related data, returning a
    // controlled not-found result when no matching record exists.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/service-centres/{serviceCentreId:guid}
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - serviceCentreId (Guid): Unique identifier of the service centre that
    // scopes the operation.
    //
    // Process:
    // 1. Delegates the get service centre business operation to
    // `_serviceCentreManagementService.GetServiceCentreAsync`, which owns the
    // related domain validation and persistence rules.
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
    [HttpGet("{serviceCentreId:guid}")]
    public async Task<ActionResult<ApiResponse<ServiceCentreResponse>>>
        GetServiceCentre(Guid serviceCentreId)
    {
        // Delegate the get service centre workflow to `_serviceCentreManagementService.GetServiceCentreAsync`, where the related business rules are enforced.
        var serviceCentre = await _serviceCentreManagementService
            .GetServiceCentreAsync(
                serviceCentreId,
                HttpContext.RequestAborted
            );

        // Stop the workflow when the required record or value could not be found.
        if (serviceCentre is null)
        {
            // Return HTTP 404 using the controller's standardized not-found response.
            return ServiceCentreNotFoundResponse();
        }

        // Map internal entities into API response DTOs so persistence-only data is not exposed.
        return Ok(
            ApiResponse<ServiceCentreResponse>.SuccessResponse(
                AdminServiceCentreResponseMapper
                    .ToServiceCentreResponse(serviceCentre),
                "Service centre retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Creates a new service centre after applying validation, uniqueness,
    // ownership, and persistence rules relevant to the workflow.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/admin/service-centres
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - request (CreateServiceCentreRequest): Validated request DTO populated from
    // the submitted JSON request body.
    //
    // Process:
    // 1. Delegates the create service centre business operation to
    // `_serviceCentreManagementService.CreateServiceCentreAsync`, which owns the
    // related domain validation and persistence rules.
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
    public async Task<ActionResult<ApiResponse<ServiceCentreResponse>>>
        CreateServiceCentre(
            [FromBody] CreateServiceCentreRequest request
        )
    {
        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the create service centre workflow to `_serviceCentreManagementService.CreateServiceCentreAsync`, where the related business rules are enforced.
            var result = await _serviceCentreManagementService
                .CreateServiceCentreAsync(
                    request,
                    HttpContext.RequestAborted
                );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return ServiceCentreFailureResponse(result.Failure);
            }

            // Return HTTP 201 and include a route that can retrieve the newly created resource.
            return CreatedAtAction(
                nameof(GetServiceCentre),
                new { serviceCentreId = result.Data!.ServiceCentreId },
                ApiResponse<ServiceCentreResponse>.SuccessResponse(
                    AdminServiceCentreResponseMapper
                        .ToServiceCentreResponse(result.Data),
                    "Service centre created successfully.",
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
                "SERVICE_CENTRE_ALREADY_EXISTS",
                "A service centre with the same name and city already exists."
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "SERVICE_CENTRE_CREATE_SAVE_FAILED",
                "The service centre could not be created. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Updates the selected service centre after validating the submitted values
    // and the record's current state.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - PUT /api/admin/service-centres/{serviceCentreId:guid}
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - serviceCentreId (Guid): Unique identifier of the service centre that
    // scopes the operation.
    // - request (UpdateServiceCentreRequest): Validated request DTO populated from
    // the submitted JSON request body.
    //
    // Process:
    // 1. Delegates the update service centre business operation to
    // `_serviceCentreManagementService.UpdateServiceCentreAsync`, which owns the
    // related domain validation and persistence rules.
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
    [HttpPut("{serviceCentreId:guid}")]
    public async Task<ActionResult<ApiResponse<ServiceCentreResponse>>>
        UpdateServiceCentre(
            Guid serviceCentreId,
            [FromBody] UpdateServiceCentreRequest request
        )
    {
        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the update service centre workflow to `_serviceCentreManagementService.UpdateServiceCentreAsync`, where the related business rules are enforced.
            var result = await _serviceCentreManagementService
                .UpdateServiceCentreAsync(
                    serviceCentreId,
                    request,
                    HttpContext.RequestAborted
                );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return ServiceCentreFailureResponse(result.Failure);
            }

            // Return HTTP 200 with the requested or updated data and the current trace identifier.
            return Ok(
                ApiResponse<ServiceCentreResponse>.SuccessResponse(
                    AdminServiceCentreResponseMapper
                        .ToServiceCentreResponse(result.Data!),
                    "Service centre updated successfully.",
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
                "SERVICE_CENTRE_ALREADY_EXISTS",
                "A service centre with the same name and city already exists."
            );
        }
        // Handle a concurrent update as HTTP 409 so a stale request cannot silently overwrite newer data.
        catch (DbUpdateConcurrencyException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "SERVICE_CENTRE_UPDATE_CONFLICT",
                "The service centre changed while this request was being processed. Refresh and try again."
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "SERVICE_CENTRE_UPDATE_SAVE_FAILED",
                "The service centre could not be updated. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Updates the selected service centre after validating the submitted values
    // and the record's current state.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - PUT /api/admin/service-centres/{serviceCentreId:guid}/status
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - serviceCentreId (Guid): Unique identifier of the service centre that
    // scopes the operation.
    // - request (UpdateServiceCentreStatusRequest): Validated request DTO
    // populated from the submitted JSON request body.
    //
    // Process:
    // 1. Delegates the update service centre status business operation to
    // `_serviceCentreManagementService.UpdateServiceCentreStatusAsync`, which owns
    // the related domain validation and persistence rules.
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
    [HttpPut("{serviceCentreId:guid}/status")]
    public async Task<ActionResult<ApiResponse<ServiceCentreResponse>>>
        UpdateServiceCentreStatus(
            Guid serviceCentreId,
            [FromBody] UpdateServiceCentreStatusRequest request
        )
    {
        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the update service centre status workflow to `_serviceCentreManagementService.UpdateServiceCentreStatusAsync`, where the related business rules are enforced.
            var result = await _serviceCentreManagementService
                .UpdateServiceCentreStatusAsync(
                    serviceCentreId,
                    request,
                    HttpContext.RequestAborted
                );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return ServiceCentreFailureResponse(result.Failure);
            }

            // Calculate or resolve `message` for use by the remaining workflow steps.
            var message = result.Data!.IsActive
                ? "Service centre activated successfully."
                : "Service centre deactivated successfully.";

            // Return HTTP 200 with the requested or updated data and the current trace identifier.
            return Ok(
                ApiResponse<ServiceCentreResponse>.SuccessResponse(
                    AdminServiceCentreResponseMapper
                        .ToServiceCentreResponse(result.Data),
                    message,
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Handle a concurrent update as HTTP 409 so a stale request cannot silently overwrite newer data.
        catch (DbUpdateConcurrencyException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "SERVICE_CENTRE_STATUS_CONFLICT",
                "The service centre changed while this request was being processed. Refresh and try again."
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "SERVICE_CENTRE_STATUS_SAVE_FAILED",
                "The service centre status could not be updated. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Builds a consistent API error response for the service centre failure
    // condition so every calling endpoint returns the same status, code, message,
    // and trace identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (3 call sites).
    //
    // Inputs:
    // - failure (AdminServiceCentreManagementFailure): Service-layer failure value
    // describing why the requested business operation did not succeed.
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
    private ObjectResult ServiceCentreFailureResponse(
        AdminServiceCentreManagementFailure failure
    )
    {
        // Return the completed helper or endpoint result to the calling code.
        return failure switch
        {
            // Map the `InvalidServiceCentreDetails` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminServiceCentreManagementFailure.InvalidServiceCentreDetails =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_SERVICE_CENTRE_DETAILS",
                    Message =
                        "Enter valid required service centre details.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `InvalidOperatingHours` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminServiceCentreManagementFailure.InvalidOperatingHours =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_OPERATING_HOURS",
                    Message =
                        "Closing time must be later than opening time.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `ServiceCentreAlreadyExists` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminServiceCentreManagementFailure.ServiceCentreAlreadyExists =>
                ConflictResponse(
                    "SERVICE_CENTRE_ALREADY_EXISTS",
                    "A service centre with the same name and city already exists."
                ),

            // Map the `ServiceCentreNotFound` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminServiceCentreManagementFailure.ServiceCentreNotFound =>
                ServiceCentreNotFoundResponse(),

            // Map the `ServiceCentreStatusRequired` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminServiceCentreManagementFailure.ServiceCentreStatusRequired =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "SERVICE_CENTRE_STATUS_REQUIRED",
                    Message =
                        "Specify whether the service centre is active.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `ServiceCentreHasActiveBookings` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminServiceCentreManagementFailure.ServiceCentreHasActiveBookings =>
                ConflictResponse(
                    "SERVICE_CENTRE_HAS_ACTIVE_BOOKINGS",
                    "This service centre cannot be deactivated while it has active bookings."
                ),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "SERVICE_CENTRE_OPERATION_FAILED",
                    Message =
                        "The service centre operation could not be completed.",
                    TraceId = HttpContext.TraceIdentifier
                }
            )
        };
    }

    // Purpose:
    // Builds a consistent API error response for the service centre not found
    // condition so every calling endpoint returns the same status, code, message,
    // and trace identifier.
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
    private NotFoundObjectResult ServiceCentreNotFoundResponse()
    {
        // Return HTTP 404 using the controller's standardized not-found response.
        return NotFound(new ApiErrorResponse
        {
            Code = "SERVICE_CENTRE_NOT_FOUND",
            Message = "Service centre not found.",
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
