using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.Vehicles;
using AutoCare.Models;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles vehicles HTTP requests under /api/vehicles. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Access is restricted by the controller authorization policy (AppRoles.Customer).
[ApiController]
[Route("api/vehicles")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Customer
)]
public class VehiclesApiController : ControllerBase
{
    private readonly IVehicleService _vehicleService;

    // Purpose:
    // Initializes VehiclesApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates VehiclesApiController.
    //
    // Inputs:
    // - vehicleService: The injected application abstraction responsible for its related workflow or external integration.
    //
    // Process:
    // 1. Stores the dependencies supplied by ASP.NET Core dependency injection so later request handlers can reuse them.
    //
    // Returns:
    // - A fully initialized controller instance ready to process requests.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    public VehiclesApiController(IVehicleService vehicleService)
    {
        // Step: Retain the vehicle service dependency so later controller operations can use it through dependency injection.
        _vehicleService = vehicleService;
    }

    // Purpose:
    // Retrieves vehicles belonging to the currently authenticated user while enforcing account-level data isolation.
    //
    // Called by:
    // The GET /api/vehicles endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Maps internal entities or service results into DTOs defined by the public API contract.
    // 3. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<VehicleResponse>>>>
        GetMyVehicles()
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var userId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (userId is null)
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the get active vehicles operation to vehicle service, which owns the related business rules.
        var vehicles = await _vehicleService
            .GetActiveVehiclesAsync(userId);

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<List<VehicleResponse>>.SuccessResponse(
                vehicles.Select(ToResponse).ToList(),
                "Vehicles retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves vehicle required by the current workflow and returns a controlled result when the requested data is unavailable.
    //
    // Called by:
    // The GET /api/vehicles/{vehicleId:guid} endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - vehicleId: The unique identifier used to locate or scope the relevant vehicle record.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Maps internal entities or service results into DTOs defined by the public API contract.
    // 3. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpGet("{vehicleId:guid}")]
    public async Task<ActionResult<ApiResponse<VehicleResponse>>> GetVehicle(
        Guid vehicleId
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var userId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (userId is null)
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the get owned active vehicle operation to vehicle service, which owns the related business rules.
        var vehicle = await _vehicleService
            .GetOwnedActiveVehicleAsync(vehicleId, userId);

        // Step: Stop when the required record or value could not be found.
        if (vehicle is null)
        {
            return VehicleNotFoundResponse();
        }

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<VehicleResponse>.SuccessResponse(
                ToResponse(vehicle),
                "Vehicle retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Creates vehicle after validating the request, authenticated user, ownership rules, and applicable business constraints.
    //
    // Called by:
    // The POST /api/vehicles endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - request: The request DTO containing the values submitted by the API caller.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Delegates the main business operation to the relevant application service instead of placing domain logic in the controller.
    // 3. Maps internal entities or service results into DTOs defined by the public API contract.
    // 4. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 201 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    // - The requested state change conflicts with current data or another request updated the record first.
    // - The database rejects or cannot persist the requested change.
    [HttpPost]
    public async Task<ActionResult<ApiResponse<VehicleResponse>>> CreateVehicle(
        [FromBody] CreateVehicleRequest request
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var userId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (userId is null)
        {
            return UnauthorizedResponse();
        }

        // Step: Run the main operation inside structured error handling.
        try
        {
            // Step: Delegate the create operation to vehicle service, which owns the related business rules.
            var result = await _vehicleService.CreateAsync(
                userId,
                request
            );

            // Step: Handle the failed operation result before returning a success response.
            if (!result.Succeeded)
            {
                return VehicleOperationFailureResponse(result.Failure);
            }

            var response = ApiResponse<VehicleResponse>.SuccessResponse(
                ToResponse(result.Vehicle!),
                "Vehicle created successfully.",
                HttpContext.TraceIdentifier
            );

            return CreatedAtAction(
                nameof(GetVehicle),
                new { vehicleId = result.Vehicle!.VehicleId },
                response
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateException)
        {
            return VehicleSaveConflictResponse();
        }
    }

    // Purpose:
    // Updates vehicle after validating ownership, submitted values, and the allowed business-state transition.
    //
    // Called by:
    // The PUT /api/vehicles/{vehicleId:guid} endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - vehicleId: The unique identifier used to locate or scope the relevant vehicle record.
    // - request: The request DTO containing the values submitted by the API caller.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Delegates the main business operation to the relevant application service instead of placing domain logic in the controller.
    // 3. Maps internal entities or service results into DTOs defined by the public API contract.
    // 4. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    // - The requested state change conflicts with current data or another request updated the record first.
    // - The database rejects or cannot persist the requested change.
    [HttpPut("{vehicleId:guid}")]
    public async Task<ActionResult<ApiResponse<VehicleResponse>>> UpdateVehicle(
        Guid vehicleId,
        [FromBody] UpdateVehicleRequest request
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var userId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (userId is null)
        {
            return UnauthorizedResponse();
        }

        // Step: Run the main operation inside structured error handling.
        try
        {
            // Step: Delegate the update operation to vehicle service, which owns the related business rules.
            var result = await _vehicleService.UpdateAsync(
                vehicleId,
                userId,
                request
            );

            // Step: Handle the failed operation result before returning a success response.
            if (!result.Succeeded)
            {
                return VehicleOperationFailureResponse(result.Failure);
            }

            return Ok(
                ApiResponse<VehicleResponse>.SuccessResponse(
                    ToResponse(result.Vehicle!),
                    "Vehicle updated successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateException)
        {
            return VehicleSaveConflictResponse();
        }
    }

    // Purpose:
    // Executes the deactivate vehicle operation and returns the result required by the calling workflow.
    //
    // Called by:
    // The DELETE /api/vehicles/{vehicleId:guid} endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - vehicleId: The unique identifier used to locate or scope the relevant vehicle record.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Delegates the main business operation to the relevant application service instead of placing domain logic in the controller.
    // 3. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    // - The requested state change conflicts with current data or another request updated the record first.
    // - The database rejects or cannot persist the requested change.
    [HttpDelete("{vehicleId:guid}")]
    public async Task<ActionResult<ApiResponse<Guid>>> DeactivateVehicle(
        Guid vehicleId
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var userId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (userId is null)
        {
            return UnauthorizedResponse();
        }

        // Step: Run the main operation inside structured error handling.
        try
        {
            // Step: Delegate the deactivate operation to vehicle service, which owns the related business rules.
            var result = await _vehicleService.DeactivateAsync(
                vehicleId,
                userId
            );

            // Step: Handle the failed operation result before returning a success response.
            if (!result.Succeeded)
            {
                return VehicleOperationFailureResponse(result.Failure);
            }

            return Ok(
                ApiResponse<Guid>.SuccessResponse(
                    vehicleId,
                    "Vehicle deactivated successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateException)
        {
            return VehicleSaveConflictResponse();
        }
    }

    // Purpose:
    // Reads the current authenticated user identifier from the claims stored in the JWT access token.
    //
    // Called by:
    // Other methods in VehiclesApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Other methods in VehiclesApiController; this helper is not exposed as a separate HTTP endpoint.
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

    // Purpose:
    // Maps internal application data into vehicle not found so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in VehiclesApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A NotFoundObjectResult used by the calling controller method.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    private NotFoundObjectResult VehicleNotFoundResponse()
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return NotFound(new ApiErrorResponse
        {
            Code = "VEHICLE_NOT_FOUND",
            Message = "Vehicle not found.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Maps internal application data into vehicle operation failure so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in VehiclesApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // - The requested state change conflicts with current data or another request updated the record first.
    private ObjectResult VehicleOperationFailureResponse(
        VehicleOperationFailure failure
    )
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return failure switch
        {
            VehicleOperationFailure.VehicleNotFound =>
                VehicleNotFoundResponse(),

            VehicleOperationFailure.DuplicateRegistrationNumber =>
                Conflict(new ApiErrorResponse
                {
                    Code = "DUPLICATE_REGISTRATION_NUMBER",
                    Message =
                        "A vehicle with this registration number already exists.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            VehicleOperationFailure.DuplicateVin =>
                Conflict(new ApiErrorResponse
                {
                    Code = "DUPLICATE_VIN",
                    Message = "A vehicle with this VIN already exists.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "VEHICLE_OPERATION_FAILED",
                    Message = "The vehicle operation could not be completed.",
                    TraceId = HttpContext.TraceIdentifier
                }
            )
        };
    }

    // Purpose:
    // Maps internal application data into vehicle save conflict so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in VehiclesApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A ConflictObjectResult used by the calling controller method.
    //
    // Expected failure cases:
    // - The requested state change conflicts with current data or another request updated the record first.
    private ConflictObjectResult VehicleSaveConflictResponse()
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return Conflict(new ApiErrorResponse
        {
            Code = "VEHICLE_SAVE_CONFLICT",
            Message =
                "Vehicle data changed while this request was being processed. Refresh and try again.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Maps internal application data into to response so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in VehiclesApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - vehicle: The vehicle value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A VehicleResponse used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private static VehicleResponse ToResponse(Vehicle vehicle)
    {
        // Step: Return the completed result object to the caller.
        return new VehicleResponse
        {
            VehicleId = vehicle.VehicleId,
            RegistrationNumber = vehicle.RegistrationNumber,
            Vin = vehicle.Vin,
            Manufacturer = vehicle.Manufacturer,
            Model = vehicle.Model,
            Variant = vehicle.Variant,
            ModelYear = vehicle.ModelYear,
            Colour = vehicle.Colour,
            MileageKm = vehicle.MileageKm,
            IsActive = vehicle.IsActive,
            CreatedAt = vehicle.CreatedAt
        };
    }
}
