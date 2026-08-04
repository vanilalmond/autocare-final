using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.RepairRecommendations;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles mechanic repair recommendations HTTP requests under /api/mechanic/bookings. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Access is restricted by the controller authorization policy (AppRoles.Mechanic).
[ApiController]
[Route("api/mechanic/bookings")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Mechanic
)]
public class MechanicRepairRecommendationsApiController : ControllerBase
{
    private readonly IRepairRecommendationService _repairService;

    // Purpose:
    // Initializes MechanicRepairRecommendationsApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates MechanicRepairRecommendationsApiController.
    //
    // Inputs:
    // - repairService: The injected application abstraction responsible for its related workflow or external integration.
    //
    // Process:
    // 1. Stores the dependencies supplied by ASP.NET Core dependency injection so later request handlers can reuse them.
    //
    // Returns:
    // - A fully initialized controller instance ready to process requests.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    public MechanicRepairRecommendationsApiController(
        IRepairRecommendationService repairService
    )
    {
        // Step: Retain the repair service dependency so later controller operations can use it through dependency injection.
        _repairService = repairService;
    }

    // Purpose:
    // Retrieves booking recommendations belonging to the currently authenticated user while enforcing account-level data isolation.
    //
    // Called by:
    // The GET /api/mechanic/bookings/{bookingId:guid}/repair-recommendations endpoint. The controller requires an authenticated JWT with role AppRoles.Mechanic.
    //
    // Inputs:
    // - bookingId: The unique identifier used to locate or scope the relevant booking record.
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
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpGet("{bookingId:guid}/repair-recommendations")]
    public async Task<
        ActionResult<ApiResponse<List<RepairRecommendationResponse>>>
    > GetMyBookingRecommendations(Guid bookingId)
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var mechanicUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(mechanicUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the get mechanic booking recommendations operation to repair service, which owns the related business rules.
        var result = await _repairService
            .GetMechanicBookingRecommendationsAsync(
                bookingId,
                mechanicUserId,
                HttpContext.RequestAborted
            );

        // Step: Handle the failed operation result before returning a success response.
        if (!result.Succeeded)
        {
            return result.Failure ==
                RepairRecommendationFailure.BookingNotAssignedToMechanic
                ? NotFoundResponse(
                    "BOOKING_NOT_FOUND",
                    "Assigned booking not found."
                )
                : RepairFailureResponse(result.Failure);
        }

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<List<RepairRecommendationResponse>>.SuccessResponse(
                result.Data!
                    .Select(RepairRecommendationResponseMapper.ToResponse)
                    .ToList(),
                "Repair recommendations retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves available parts for booking required by the current workflow and returns a controlled result when the requested data is unavailable.
    //
    // Called by:
    // The GET /api/mechanic/bookings/{bookingId:guid}/available-parts endpoint. The controller requires an authenticated JWT with role AppRoles.Mechanic.
    //
    // Inputs:
    // - bookingId: The unique identifier used to locate or scope the relevant booking record.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Delegates the main business operation to the relevant application service instead of placing domain logic in the controller.
    // 4. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpGet("{bookingId:guid}/available-parts")]
    public async Task<
        ActionResult<ApiResponse<List<AvailableServiceCentrePartResponse>>>
    > GetAvailablePartsForBooking(Guid bookingId)
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var mechanicUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(mechanicUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the get available parts for mechanic operation to repair service, which owns the related business rules.
        var result = await _repairService.GetAvailablePartsForMechanicAsync(
            bookingId,
            mechanicUserId,
            HttpContext.RequestAborted
        );

        // Step: Handle the failed operation result before returning a success response.
        if (!result.Succeeded)
        {
            return result.Failure ==
                RepairRecommendationFailure.BookingNotAssignedToMechanic
                ? NotFoundResponse(
                    "BOOKING_NOT_FOUND",
                    "Assigned booking not found."
                )
                : RepairFailureResponse(result.Failure);
        }

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<List<AvailableServiceCentrePartResponse>>
                .SuccessResponse(
                    result.Data!.ToList(),
                    "Available service-centre parts retrieved successfully.",
                    HttpContext.TraceIdentifier
                )
        );
    }

    // Purpose:
    // Creates recommendation after validating the request, authenticated user, ownership rules, and applicable business constraints.
    //
    // Called by:
    // The POST /api/mechanic/bookings/{bookingId:guid}/repair-recommendations endpoint. The controller requires an authenticated JWT with role AppRoles.Mechanic.
    //
    // Inputs:
    // - bookingId: The unique identifier used to locate or scope the relevant booking record.
    // - request: The request DTO containing the values submitted by the API caller.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Delegates the main business operation to the relevant application service instead of placing domain logic in the controller.
    // 4. Maps internal entities or service results into DTOs defined by the public API contract.
    // 5. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - An HTTP result containing the requested data or operation outcome.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - The requested state change conflicts with current data or another request updated the record first.
    // - The database rejects or cannot persist the requested change.
    [HttpPost("{bookingId:guid}/repair-recommendations")]
    public async Task<ActionResult<ApiResponse<RepairRecommendationResponse>>>
        CreateRecommendation(
            Guid bookingId,
            [FromBody] CreateRepairRecommendationRequest request
        )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var mechanicUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(mechanicUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Run the main operation inside structured error handling.
        try
        {
            // Step: Delegate the create for mechanic operation to repair service, which owns the related business rules.
            var result = await _repairService.CreateForMechanicAsync(
                bookingId,
                mechanicUserId,
                request,
                HttpContext.RequestAborted
            );

            // Step: Handle the failed operation result before returning a success response.
            if (!result.Succeeded)
            {
                return RepairFailureResponse(result.Failure);
            }

            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<RepairRecommendationResponse>.SuccessResponse(
                    RepairRecommendationResponseMapper.ToResponse(
                        result.Recommendation!
                    ),
                    "Repair recommendation created and sent for customer approval.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateConcurrencyException)
        {
            return InventoryConflictResponse(
                "INVENTORY_RESERVATION_CONFLICT",
                "Inventory changed while this request was being processed. Refresh and try again."
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateException)
        {
            return InventoryConflictResponse(
                "REPAIR_RECOMMENDATION_SAVE_CONFLICT",
                "The repair recommendation could not be saved. Refresh and try again."
            );
        }
    }

    [HttpPut(
        "{bookingId:guid}/repair-recommendations/{recommendationId:guid}/cancel"
    )]
    // Purpose:
    // Cancels recommendation after confirming ownership and verifying that the current state still permits cancellation.
    //
    // Called by:
    // Other methods in MechanicRepairRecommendationsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - bookingId: The unique identifier used to locate or scope the relevant booking record.
    // - recommendationId: The unique identifier used to locate or scope the relevant recommendation record.
    // - request: The request DTO containing the values submitted by the API caller.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    // 3. Delegates the main business operation to the relevant application service instead of placing domain logic in the controller.
    // 4. Maps internal entities or service results into DTOs defined by the public API contract.
    //
    // Returns:
    // - A Task<ActionResult<ApiResponse<RepairRecommendationResponse>>> used by the calling controller method.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - The requested state change conflicts with current data or another request updated the record first.
    // - The database rejects or cannot persist the requested change.
    public async Task<ActionResult<ApiResponse<RepairRecommendationResponse>>>
        CancelRecommendation(
            Guid bookingId,
            Guid recommendationId,
            [FromBody] CancelRepairRecommendationRequest request
        )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var mechanicUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(mechanicUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Run the main operation inside structured error handling.
        try
        {
            // Step: Delegate the cancel for mechanic operation to repair service, which owns the related business rules.
            var result = await _repairService.CancelForMechanicAsync(
                bookingId,
                recommendationId,
                mechanicUserId,
                request,
                HttpContext.RequestAborted
            );

            // Step: Handle the failed operation result before returning a success response.
            if (!result.Succeeded)
            {
                return RepairFailureResponse(result.Failure);
            }

            return Ok(
                ApiResponse<RepairRecommendationResponse>.SuccessResponse(
                    RepairRecommendationResponseMapper.ToResponse(
                        result.Recommendation!
                    ),
                    "Repair recommendation cancelled successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            return InventoryConflictResponse(
                "INVENTORY_RESERVATION_CONFLICT",
                "Inventory changed while this cancellation was being processed. Refresh and try again."
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateException)
        {
            return InventoryConflictResponse(
                "INVENTORY_RESERVATION_CONFLICT",
                "The inventory reservation release could not be completed. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Reads the current authenticated user identifier from the claims stored in the JWT access token.
    //
    // Called by:
    // Other methods in MechanicRepairRecommendationsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Other methods in MechanicRepairRecommendationsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Maps internal application data into repair failure so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in MechanicRepairRecommendationsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    private ObjectResult RepairFailureResponse(
        RepairRecommendationFailure failure
    )
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return failure switch
        {
            RepairRecommendationFailure.BookingNotFound =>
                NotFoundResponse(
                    "BOOKING_NOT_FOUND",
                    "Assigned booking not found."
                ),

            RepairRecommendationFailure.BookingNotAssignedToMechanic =>
                StatusCode(
                    StatusCodes.Status403Forbidden,
                    new ApiErrorResponse
                    {
                        Code = "BOOKING_NOT_ASSIGNED_TO_MECHANIC",
                        Message = "This booking is not assigned to you.",
                        TraceId = HttpContext.TraceIdentifier
                    }
                ),

            RepairRecommendationFailure.BookingServiceCentreRequired =>
                BadRequestResponse(
                    "BOOKING_SERVICE_CENTRE_REQUIRED",
                    "This booking does not have a selected service centre."
                ),

            RepairRecommendationFailure.BookingNotInProgress =>
                BadRequestResponse(
                    "BOOKING_NOT_IN_PROGRESS",
                    "Additional repair recommendations can only be created while service is in progress."
                ),

            RepairRecommendationFailure.NoRecommendationItems =>
                BadRequestResponse(
                    "REPAIR_ITEMS_REQUIRED",
                    "Add at least one repair recommendation item."
                ),

            RepairRecommendationFailure.InvalidRepairItemType =>
                BadRequestResponse(
                    "INVALID_REPAIR_ITEM_TYPE",
                    "One or more repair item types are invalid."
                ),

            RepairRecommendationFailure.PartRequired =>
                BadRequestResponse(
                    "PART_REQUIRED",
                    "Every Part item must select a catalogue part."
                ),

            RepairRecommendationFailure.PartQuantityMustBeWhole =>
                BadRequestResponse(
                    "PART_QUANTITY_MUST_BE_WHOLE",
                    "Part quantity must be a whole number greater than zero."
                ),

            RepairRecommendationFailure.PartNotAllowedForItemType =>
                BadRequestResponse(
                    "PART_NOT_ALLOWED_FOR_ITEM_TYPE",
                    "Only Part items can include a catalogue part."
                ),

            RepairRecommendationFailure.PartUnavailableAtServiceCentre =>
                BadRequestResponse(
                    "PART_UNAVAILABLE_AT_SERVICE_CENTRE",
                    "Every selected part must be active and available in the booking's service centre inventory."
                ),

            RepairRecommendationFailure.InvalidRecommendationTotal =>
                BadRequestResponse(
                    "INVALID_RECOMMENDATION_TOTAL",
                    "The total estimated repair amount must be greater than zero."
                ),

            RepairRecommendationFailure.RecommendationNotFound =>
                NotFoundResponse(
                    "RECOMMENDATION_NOT_FOUND",
                    "Repair recommendation not found."
                ),

            RepairRecommendationFailure.BookingCannotChangeRecommendation =>
                InventoryConflictResponse(
                    "BOOKING_CANNOT_CHANGE_REPAIR_RECOMMENDATION",
                    "Repair recommendations cannot be cancelled after the booking is closed."
                ),

            RepairRecommendationFailure.RecommendationCannotBeCancelled =>
                InventoryConflictResponse(
                    "RECOMMENDATION_CANNOT_BE_CANCELLED",
                    "This repair recommendation cannot be cancelled."
                ),

            RepairRecommendationFailure.InventoryReservationUnavailable =>
                InventoryConflictResponse(
                    "INVENTORY_RESERVATION_CONFLICT",
                    "Inventory reservation data is no longer available. Refresh and try again."
                ),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "REPAIR_RECOMMENDATION_OPERATION_FAILED",
                    Message = "The repair recommendation operation could not be completed.",
                    TraceId = HttpContext.TraceIdentifier
                }
            )
        };
    }

    // Purpose:
    // Maps internal application data into not found so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in MechanicRepairRecommendationsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - code: A value used to construct the controlled error response shown to the caller.
    // - message: A value used to construct the controlled error response shown to the caller.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A NotFoundObjectResult used by the calling controller method.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    private NotFoundObjectResult NotFoundResponse(string code, string message)
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return NotFound(new ApiErrorResponse
        {
            Code = code,
            Message = message,
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Maps internal application data into bad request so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in MechanicRepairRecommendationsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - code: A value used to construct the controlled error response shown to the caller.
    // - message: A value used to construct the controlled error response shown to the caller.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A BadRequestObjectResult used by the calling controller method.
    //
    // Expected failure cases:
    // - Submitted data is missing, malformed, or violates a validation rule.
    private BadRequestObjectResult BadRequestResponse(
        string code,
        string message
    )
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return BadRequest(new ApiErrorResponse
        {
            Code = code,
            Message = message,
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Maps internal application data into inventory conflict so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in MechanicRepairRecommendationsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - code: A value used to construct the controlled error response shown to the caller.
    // - message: A value used to construct the controlled error response shown to the caller.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A ConflictObjectResult used by the calling controller method.
    //
    // Expected failure cases:
    // - The requested state change conflicts with current data or another request updated the record first.
    private ConflictObjectResult InventoryConflictResponse(
        string code,
        string message
    )
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return Conflict(new ApiErrorResponse
        {
            Code = code,
            Message = message,
            TraceId = HttpContext.TraceIdentifier
        });
    }
}
