using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.ServiceCentres;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller responsibility:
// Provides administrator-only endpoints for viewing mechanics assigned to a
// service centre, finding mechanics available for assignment, assigning a
// mechanic to a centre, and removing an assignment when business rules allow it.
//
// Security and design notes:
// - Every endpoint requires a JWT containing the Admin role.
// - Business rules remain in services or explicit workflow code; the controller
//   owns HTTP binding, response mapping, and safe error translation.
[ApiController]
[Route("api/admin/service-centres/{serviceCentreId:guid}/mechanics")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Admin
)]
public class AdminServiceCentreMechanicsApiController : ControllerBase
{
    private readonly IAdminServiceCentreManagementService
        _serviceCentreManagementService;

    // Purpose:
    // Initializes AdminServiceCentreMechanicsApiController and stores the
    // dependencies required by its API request handlers.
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
    public AdminServiceCentreMechanicsApiController(
        IAdminServiceCentreManagementService serviceCentreManagementService
    )
    {
        // Store `serviceCentreManagementService` in `_serviceCentreManagementService` so later request handlers can reuse the injected dependency.
        _serviceCentreManagementService = serviceCentreManagementService;
    }

    // Purpose:
    // Retrieves mechanics currently assigned to the selected service centre.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/service-centres/{serviceCentreId:guid}/mechanics
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - serviceCentreId (Guid): Unique identifier of the service centre that
    // scopes the operation.
    //
    // Process:
    // 1. Delegates the get mechanic assignments business operation to
    // `_serviceCentreManagementService.GetMechanicAssignmentsAsync`, which owns
    // the related domain validation and persistence rules.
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
    [HttpGet]
    public async Task<
        ActionResult<
            ApiResponse<List<ServiceCentreMechanicAssignmentResponse>>
        >
    > GetMechanicsForServiceCentre(Guid serviceCentreId)
    {
        // Delegate the get mechanic assignments workflow to `_serviceCentreManagementService.GetMechanicAssignmentsAsync`, where the related business rules are enforced.
        var result = await _serviceCentreManagementService
            .GetMechanicAssignmentsAsync(
                serviceCentreId,
                HttpContext.RequestAborted
            );

        // Stop when the service reports failure and translate its validation details into the appropriate API error response.
        if (!result.Succeeded)
        {
            // Return the completed helper or endpoint result to the calling code.
            return MechanicFailureResponse(result.Failure);
        }

        // Map internal entities into API response DTOs so persistence-only data is not exposed.
        return Ok(
            ApiResponse<List<ServiceCentreMechanicAssignmentResponse>>
                .SuccessResponse(
                    result.Data!
                        .Select(
                            AdminServiceCentreResponseMapper
                                .ToMechanicAssignmentResponse
                        )
                        .ToList(),
                    "Service centre mechanics retrieved successfully.",
                    HttpContext.TraceIdentifier
                )
        );
    }

    // Purpose:
    // Retrieves active mechanics who are eligible and not already assigned to the
    // selected service centre.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/service-centres/{serviceCentreId:guid}/mechanics/available
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - serviceCentreId (Guid): Unique identifier of the service centre that
    // scopes the operation.
    //
    // Process:
    // 1. Delegates the get available mechanics business operation to
    // `_serviceCentreManagementService.GetAvailableMechanicsAsync`, which owns the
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
    [HttpGet("available")]
    public async Task<
        ActionResult<
            ApiResponse<List<ServiceCentreMechanicCandidateResponse>>
        >
    > GetAvailableMechanicsForServiceCentre(Guid serviceCentreId)
    {
        // Delegate the get available mechanics workflow to `_serviceCentreManagementService.GetAvailableMechanicsAsync`, where the related business rules are enforced.
        var result = await _serviceCentreManagementService
            .GetAvailableMechanicsAsync(
                serviceCentreId,
                HttpContext.RequestAborted
            );

        // Stop when the service reports failure and translate its validation details into the appropriate API error response.
        if (!result.Succeeded)
        {
            // Return the completed helper or endpoint result to the calling code.
            return MechanicFailureResponse(result.Failure);
        }

        // Map internal entities into API response DTOs so persistence-only data is not exposed.
        return Ok(
            ApiResponse<List<ServiceCentreMechanicCandidateResponse>>
                .SuccessResponse(
                    result.Data!
                        .Select(
                            AdminServiceCentreResponseMapper
                                .ToMechanicCandidateResponse
                        )
                        .ToList(),
                    "Available mechanics retrieved successfully.",
                    HttpContext.TraceIdentifier
                )
        );
    }

    // Purpose:
    // Assigns an active mechanic account to a service centre after validating that
    // the centre and mechanic exist and no conflicting assignment is present.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/admin/service-centres/{serviceCentreId:guid}/mechanics/{mechanicUserId}
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - serviceCentreId (Guid): Unique identifier of the service centre that
    // scopes the operation.
    // - mechanicUserId (string): Identity user ID of the mechanic being assigned
    // or removed.
    //
    // Process:
    // 1. Resolves the authenticated administrator or user ID from JWT claims
    // before performing an attributable or user-specific operation.
    // 2. Delegates the assign mechanic business operation to
    // `_serviceCentreManagementService.AssignMechanicAsync`, which owns the
    // related domain validation and persistence rules.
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
    // - A concurrent update is converted into HTTP 409 so stale data is not
    // silently overwritten.
    // - A database save failure is converted into a controlled conflict response
    // without exposing persistence details.
    [HttpPost("{mechanicUserId}")]
    public async Task<
        ActionResult<ApiResponse<ServiceCentreMechanicAssignmentResponse>>
    > AssignMechanicToServiceCentre(
        Guid serviceCentreId,
        string mechanicUserId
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
            // Delegate the assign mechanic workflow to `_serviceCentreManagementService.AssignMechanicAsync`, where the related business rules are enforced.
            var result = await _serviceCentreManagementService
                .AssignMechanicAsync(
                    serviceCentreId,
                    mechanicUserId,
                    adminUserId,
                    HttpContext.RequestAborted
                );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return MechanicFailureResponse(result.Failure);
            }

            // Return HTTP 201 and include a route that can retrieve the newly created resource.
            return CreatedAtAction(
                nameof(GetMechanicsForServiceCentre),
                new { serviceCentreId },
                ApiResponse<ServiceCentreMechanicAssignmentResponse>
                    .SuccessResponse(
                        AdminServiceCentreResponseMapper
                            .ToMechanicAssignmentResponse(result.Data!),
                        "Mechanic assigned to service centre successfully.",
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
                "MECHANIC_ALREADY_ASSIGNED_TO_SERVICE_CENTRE",
                "This mechanic is already assigned to the service centre."
            );
        }
        // Handle the PostgreSQL constraint violation explicitly and return a stable conflict code to the caller.
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "SERVICE_CENTRE_MECHANIC_ASSIGNMENT_CONFLICT",
                "The assignment changed while this request was being processed. Refresh and try again."
            );
        }
        // Handle a concurrent update as HTTP 409 so a stale request cannot silently overwrite newer data.
        catch (DbUpdateConcurrencyException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "SERVICE_CENTRE_MECHANIC_ASSIGNMENT_CONFLICT",
                "The assignment changed while this request was being processed. Refresh and try again."
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "SERVICE_CENTRE_MECHANIC_ASSIGNMENT_SAVE_FAILED",
                "The mechanic assignment could not be saved. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Removes a mechanic from a service centre only when active booking
    // assignments do not require the relationship to remain in place.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - DELETE /api/admin/service-centres/{serviceCentreId:guid}/mechanics/{mechanicUserId}
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - serviceCentreId (Guid): Unique identifier of the service centre that
    // scopes the operation.
    // - mechanicUserId (string): Identity user ID of the mechanic being assigned
    // or removed.
    //
    // Process:
    // 1. Delegates the remove mechanic business operation to
    // `_serviceCentreManagementService.RemoveMechanicAsync`, which owns the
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
    [HttpDelete("{mechanicUserId}")]
    public async Task<
        ActionResult<ApiResponse<ServiceCentreMechanicAssignmentResponse>>
    > RemoveMechanicFromServiceCentre(
        Guid serviceCentreId,
        string mechanicUserId
    )
    {
        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the remove mechanic workflow to `_serviceCentreManagementService.RemoveMechanicAsync`, where the related business rules are enforced.
            var result = await _serviceCentreManagementService
                .RemoveMechanicAsync(
                    serviceCentreId,
                    mechanicUserId,
                    HttpContext.RequestAborted
                );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return MechanicFailureResponse(result.Failure);
            }

            // Return HTTP 200 with the requested or updated data and the current trace identifier.
            return Ok(
                ApiResponse<ServiceCentreMechanicAssignmentResponse>
                    .SuccessResponse(
                        AdminServiceCentreResponseMapper
                            .ToMechanicAssignmentResponse(result.Data!),
                        "Mechanic removed from service centre successfully.",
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
                "SERVICE_CENTRE_MECHANIC_REMOVAL_CONFLICT",
                "The assignment changed while this request was being processed. Refresh and try again."
            );
        }
        // Handle a concurrent update as HTTP 409 so a stale request cannot silently overwrite newer data.
        catch (DbUpdateConcurrencyException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "SERVICE_CENTRE_MECHANIC_REMOVAL_CONFLICT",
                "The assignment changed while this request was being processed. Refresh and try again."
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "SERVICE_CENTRE_MECHANIC_REMOVAL_SAVE_FAILED",
                "The mechanic assignment could not be removed. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Builds a consistent API error response for the mechanic failure condition so
    // every calling endpoint returns the same status, code, message, and trace
    // identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (4 call sites).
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
    // - HTTP 404 when the requested record does not exist.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    private ObjectResult MechanicFailureResponse(
        AdminServiceCentreManagementFailure failure
    )
    {
        // Return the completed helper or endpoint result to the calling code.
        return failure switch
        {
            // Map the `ServiceCentreNotFound` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminServiceCentreManagementFailure.ServiceCentreNotFound =>
                NotFound(new ApiErrorResponse
                {
                    Code = "SERVICE_CENTRE_NOT_FOUND",
                    Message = "Service centre not found.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `ServiceCentreInactive` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminServiceCentreManagementFailure.ServiceCentreInactive =>
                ConflictResponse(
                    "SERVICE_CENTRE_INACTIVE",
                    "Mechanics cannot be assigned to an inactive service centre."
                ),

            // Map the `MechanicNotFound` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminServiceCentreManagementFailure.MechanicNotFound =>
                NotFound(new ApiErrorResponse
                {
                    Code = "MECHANIC_NOT_FOUND",
                    Message = "The selected active mechanic was not found.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `MechanicAlreadyAssigned` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminServiceCentreManagementFailure.MechanicAlreadyAssigned =>
                ConflictResponse(
                    "MECHANIC_ALREADY_ASSIGNED_TO_SERVICE_CENTRE",
                    "This mechanic is already assigned to the service centre."
                ),

            // Map the `MechanicAssignmentNotFound` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminServiceCentreManagementFailure.MechanicAssignmentNotFound =>
                NotFound(new ApiErrorResponse
                {
                    Code = "SERVICE_CENTRE_MECHANIC_ASSIGNMENT_NOT_FOUND",
                    Message =
                        "The mechanic is not assigned to this service centre.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            AdminServiceCentreManagementFailure
                .MechanicHasActiveServiceCentreBookings =>
                ConflictResponse(
                    "MECHANIC_HAS_ACTIVE_SERVICE_CENTRE_BOOKINGS",
                    "The mechanic cannot be removed while they have assigned or in-progress bookings at this service centre."
                ),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "SERVICE_CENTRE_MECHANIC_OPERATION_FAILED",
                    Message =
                        "The service centre mechanic operation could not be completed.",
                    TraceId = HttpContext.TraceIdentifier
                }
            )
        };
    }

    // Purpose:
    // Retrieves the requested service-centre mechanic assignment and its related
    // data, returning a controlled not-found result when no matching record
    // exists.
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
