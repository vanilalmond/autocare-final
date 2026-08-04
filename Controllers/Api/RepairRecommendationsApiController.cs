using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.RepairRecommendations;
using AutoCare.Models.Enums;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles repair recommendations HTTP requests under /api/repair-recommendations. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Access is restricted by the controller authorization policy (AppRoles.Customer).
[ApiController]
[Route("api/repair-recommendations")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Customer
)]
public class RepairRecommendationsApiController : ControllerBase
{
    private readonly IRepairRecommendationService _repairService;

    // Purpose:
    // Initializes RepairRecommendationsApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates RepairRecommendationsApiController.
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
    public RepairRecommendationsApiController(
        IRepairRecommendationService repairService
    )
    {
        // Step: Retain the repair service dependency so later controller operations can use it through dependency injection.
        _repairService = repairService;
    }

    // Purpose:
    // Retrieves recommendations belonging to the currently authenticated user while enforcing account-level data isolation.
    //
    // Called by:
    // The GET /api/repair-recommendations endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - status: The status value supplied by model binding or the calling method.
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
        ActionResult<ApiResponse<List<RepairRecommendationResponse>>>
    > GetMyRecommendations(
        [FromQuery] AdditionalRepairRecommendationStatus? status
    )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the get customer recommendations operation to repair service, which owns the related business rules.
        var recommendations = await _repairService
            .GetCustomerRecommendationsAsync(
                customerUserId,
                status,
                HttpContext.RequestAborted
            );

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<List<RepairRecommendationResponse>>.SuccessResponse(
                recommendations
                    .Select(RepairRecommendationResponseMapper.ToResponse)
                    .ToList(),
                "Repair recommendations retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves recommendation required by the current workflow and returns a controlled result when the requested data is unavailable.
    //
    // Called by:
    // The GET /api/repair-recommendations/{recommendationId:guid} endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - recommendationId: The unique identifier used to locate or scope the relevant recommendation record.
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
    [HttpGet("{recommendationId:guid}")]
    public async Task<ActionResult<ApiResponse<RepairRecommendationResponse>>>
        GetRecommendation(Guid recommendationId)
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Delegate the get customer recommendation operation to repair service, which owns the related business rules.
        var recommendation = await _repairService
            .GetCustomerRecommendationAsync(
                recommendationId,
                customerUserId,
                HttpContext.RequestAborted
            );

        // Step: Stop when the required record or value could not be found.
        if (recommendation is null)
        {
            return RecommendationNotFoundResponse();
        }

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<RepairRecommendationResponse>.SuccessResponse(
                RepairRecommendationResponseMapper.ToResponse(recommendation),
                "Repair recommendation retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Records the customer's approval or rejection decision for a repair recommendation and applies the related inventory rules.
    //
    // Called by:
    // The PUT /api/repair-recommendations/{recommendationId:guid}/decision endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - recommendationId: The unique identifier used to locate or scope the relevant recommendation record.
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
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - Authentication fails or the token does not contain a usable user identifier.
    // - The requested state change conflicts with current data or another request updated the record first.
    // - The database rejects or cannot persist the requested change.
    [HttpPut("{recommendationId:guid}/decision")]
    public async Task<ActionResult<ApiResponse<RepairRecommendationResponse>>>
        SubmitDecision(
            Guid recommendationId,
            [FromBody] CustomerRepairDecisionRequest request
        )
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var customerUserId = GetCurrentUserId();

        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return UnauthorizedResponse();
        }

        // Step: Run the main operation inside structured error handling.
        try
        {
            // Step: Delegate the submit customer decision operation to repair service, which owns the related business rules.
            var result = await _repairService.SubmitCustomerDecisionAsync(
                recommendationId,
                customerUserId,
                request,
                HttpContext.RequestAborted
            );

            // Step: Handle the failed operation result before returning a success response.
            if (!result.Succeeded)
            {
                return RepairFailureResponse(result.Failure);
            }

            var message = result.Recommendation!.Status ==
                AdditionalRepairRecommendationStatus.Approved
                ? "Additional repair recommendation approved and required parts reserved successfully."
                : "Additional repair recommendation rejected successfully.";

            return Ok(
                ApiResponse<RepairRecommendationResponse>.SuccessResponse(
                    RepairRecommendationResponseMapper.ToResponse(
                        result.Recommendation
                    ),
                    message,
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
                "Inventory changed while this request was being processed. Refresh and try again."
            );
        }
        // Step: Handle the database conflict and convert it into a controlled application result.
        catch (DbUpdateException)
        {
            return InventoryConflictResponse(
                "INVENTORY_RESERVATION_CONFLICT",
                "The inventory reservation could not be completed. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Reads the current authenticated user identifier from the claims stored in the JWT access token.
    //
    // Called by:
    // Other methods in RepairRecommendationsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Other methods in RepairRecommendationsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Maps internal application data into recommendation not found so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in RepairRecommendationsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    private NotFoundObjectResult RecommendationNotFoundResponse()
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return NotFound(new ApiErrorResponse
        {
            Code = "RECOMMENDATION_NOT_FOUND",
            Message = "Repair recommendation not found.",
            TraceId = HttpContext.TraceIdentifier
        });
    }

    // Purpose:
    // Maps internal application data into repair failure so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in RepairRecommendationsApiController; this helper is not exposed as a separate HTTP endpoint.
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
            RepairRecommendationFailure.RecommendationNotFound =>
                RecommendationNotFoundResponse(),

            RepairRecommendationFailure.InvalidCustomerDecision =>
                BadRequestResponse(
                    "INVALID_RECOMMENDATION_DECISION",
                    "Decision must be APPROVE or REJECT."
                ),

            RepairRecommendationFailure.RejectionReasonRequired =>
                BadRequestResponse(
                    "REJECTION_REASON_REQUIRED",
                    "A reason is required when rejecting a repair recommendation."
                ),

            RepairRecommendationFailure.RecommendationAlreadyDecided =>
                InventoryConflictResponse(
                    "RECOMMENDATION_ALREADY_DECIDED",
                    "This repair recommendation has already been decided."
                ),

            RepairRecommendationFailure.BookingServiceCentreRequired =>
                BadRequestResponse(
                    "BOOKING_SERVICE_CENTRE_REQUIRED",
                    "This booking does not have a selected service centre for part reservation."
                ),

            RepairRecommendationFailure.InvalidPartReservationData =>
                InventoryConflictResponse(
                    "INVALID_PART_RESERVATION_DATA",
                    "One or more part recommendation items do not have a valid whole-number quantity."
                ),

            RepairRecommendationFailure.PartReservationAlreadyExists =>
                InventoryConflictResponse(
                    "PART_RESERVATION_ALREADY_EXISTS",
                    "Part reservations already exist for this repair recommendation."
                ),

            RepairRecommendationFailure.PartNotInServiceCentreInventory =>
                InventoryConflictResponse(
                    "PART_NOT_IN_SERVICE_CENTRE_INVENTORY",
                    "One or more recommended parts are not available at this booking's service centre."
                ),

            RepairRecommendationFailure.PartInactive =>
                InventoryConflictResponse(
                    "PART_INACTIVE",
                    "One or more recommended parts are no longer active."
                ),

            RepairRecommendationFailure.InsufficientPartStock =>
                InventoryConflictResponse(
                    "INSUFFICIENT_PART_STOCK",
                    "Insufficient available stock exists for one or more recommended parts."
                ),

            RepairRecommendationFailure.InventoryReservationUnavailable =>
                InventoryConflictResponse(
                    "INVENTORY_RESERVATION_CONFLICT",
                    "Inventory changed while the decision was being processed. Refresh and try again."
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
    // Maps internal application data into bad request so the API exposes only the fields defined by its public response contract.
    //
    // Called by:
    // Other methods in RepairRecommendationsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // Other methods in RepairRecommendationsApiController; this helper is not exposed as a separate HTTP endpoint.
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
