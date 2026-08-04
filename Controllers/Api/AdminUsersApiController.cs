using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.AdminUsers;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller responsibility:
// Provides administrator-only endpoints for listing users, retrieving one user,
// creating staff accounts, activating or deactivating users, and changing
// permitted staff roles. The controller delegates Identity and business-rule
// handling to IAdminUserManagementService.
//
// Security and design notes:
// - Every endpoint requires a JWT containing the Admin role.
// - Business rules remain in services or explicit workflow code; the controller
//   owns HTTP binding, response mapping, and safe error translation.
[ApiController]
[Route("api/admin/users")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Admin
)]
public class AdminUsersApiController : ControllerBase
{
    private readonly IAdminUserManagementService
        _adminUserManagementService;

    // Purpose:
    // Initializes AdminUsersApiController and stores the dependencies required by
    // its API request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when the controller is instantiated for an
    // incoming request.
    //
    // Inputs:
    // - adminUserManagementService (IAdminUserManagementService): Injected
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
    public AdminUsersApiController(
        IAdminUserManagementService adminUserManagementService
    )
    {
        // Store `adminUserManagementService` in `_adminUserManagementService` so later request handlers can reuse the injected dependency.
        _adminUserManagementService = adminUserManagementService;
    }

    // Purpose:
    // Retrieves user accounts required by the administration workflow and maps the
    // stored data into API response models.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/users
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - search (string?): Optional free-text filter applied to the relevant name,
    // code, number, or identifier fields.
    // - role (string?): Value supplied to the operation as `role`.
    // - pageNumber (int): One-based page number requested by the API caller.
    // - pageSize (int): Maximum number of records to include in the returned page.
    //
    // Process:
    // 1. Delegates the get users business operation to
    // `_adminUserManagementService.GetUsersAsync`, which owns the related domain
    // validation and persistence rules.
    // 2. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    [HttpGet]
    public async Task<
        ActionResult<ApiResponse<PagedResult<AdminUserResponse>>>
    > GetUsers(
        [FromQuery] string? search = null,
        [FromQuery] string? role = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20
    )
    {
        // Delegate the get users workflow to `_adminUserManagementService.GetUsersAsync`, where the related business rules are enforced.
        var page = await _adminUserManagementService.GetUsersAsync(
            search,
            role,
            pageNumber,
            pageSize,
            HttpContext.RequestAborted
        );

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<PagedResult<AdminUserResponse>>
                .SuccessResponse(
                    new PagedResult<AdminUserResponse>
                    {
                        Items = page.Items
                            .Select(AdminUserResponseMapper.ToResponse)
                            .ToList(),
                        PageNumber = page.PageNumber,
                        PageSize = page.PageSize,
                        TotalCount = page.TotalCount
                    },
                    "Users retrieved successfully.",
                    HttpContext.TraceIdentifier
                )
        );
    }

    // Purpose:
    // Retrieves the requested user account and its related data, returning a
    // controlled not-found result when no matching record exists.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/users/{userId}
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - userId (string): Identity user ID of the account being read or changed.
    //
    // Process:
    // 1. Delegates the get user business operation to
    // `_adminUserManagementService.GetUserAsync`, which owns the related domain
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
    [HttpGet("{userId}")]
    public async Task<ActionResult<ApiResponse<AdminUserResponse>>> GetUser(
        string userId
    )
    {
        // Delegate the get user workflow to `_adminUserManagementService.GetUserAsync`, where the related business rules are enforced.
        var user = await _adminUserManagementService.GetUserAsync(
            userId,
            HttpContext.RequestAborted
        );

        // Stop the workflow when the required record or value could not be found.
        if (user is null)
        {
            // Return HTTP 404 using the controller's standardized not-found response.
            return UserNotFoundResponse();
        }

        // Map internal entities into API response DTOs so persistence-only data is not exposed.
        return Ok(
            ApiResponse<AdminUserResponse>.SuccessResponse(
                AdminUserResponseMapper.ToResponse(user),
                "User retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Creates a new administrator, manager, or mechanic account with the requested
    // role and activation state.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/admin/users/staff
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - request (CreateStaffUserRequest): Validated request DTO populated from the
    // submitted JSON request body.
    //
    // Process:
    // 1. Delegates the create staff user business operation to
    // `_adminUserManagementService.CreateStaffUserAsync`, which owns the related
    // domain validation and persistence rules.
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
    // - A database save failure is converted into a controlled conflict response
    // without exposing persistence details.
    // - Expected business-rule failures are translated by a shared response-
    // mapping helper.
    [HttpPost("staff")]
    public async Task<ActionResult<ApiResponse<AdminUserResponse>>>
        CreateStaffUser([FromBody] CreateStaffUserRequest request)
    {
        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the create staff user workflow to `_adminUserManagementService.CreateStaffUserAsync`, where the related business rules are enforced.
            var result = await _adminUserManagementService
                .CreateStaffUserAsync(
                    request,
                    HttpContext.RequestAborted
                );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return OperationFailureResponse(result);
            }

            // Return HTTP 201 and include a route that can retrieve the newly created resource.
            return CreatedAtAction(
                nameof(GetUser),
                new { userId = result.User!.User.Id },
                ApiResponse<AdminUserResponse>.SuccessResponse(
                    AdminUserResponseMapper.ToResponse(result.User),
                    "Staff account created successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "STAFF_ACCOUNT_CREATE_SAVE_FAILED",
                "The staff account could not be created. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Activates or deactivates a user account while preventing prohibited self-
    // deactivation and protected-account changes.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - PUT /api/admin/users/{userId}/status
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - userId (string): Identity user ID of the account being read or changed.
    // - request (UpdateUserStatusRequest): Validated request DTO populated from
    // the submitted JSON request body.
    //
    // Process:
    // 1. Resolves the authenticated administrator or user ID from JWT claims
    // before performing an attributable or user-specific operation.
    // 2. Delegates the update user status business operation to
    // `_adminUserManagementService.UpdateUserStatusAsync`, which owns the related
    // domain validation and persistence rules.
    // 3. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    // - HTTP 401 when the authenticated user cannot be resolved from the JWT
    // claims.
    //
    // Failure handling:
    // - A concurrent update is converted into HTTP 409 so stale data is not
    // silently overwritten.
    // - A database save failure is converted into a controlled conflict response
    // without exposing persistence details.
    // - Missing authenticated user claims produce HTTP 401 before protected data
    // is changed.
    // - Expected business-rule failures are translated by a shared response-
    // mapping helper.
    [HttpPut("{userId}/status")]
    public async Task<ActionResult<ApiResponse<AdminUserResponse>>>
        UpdateUserStatus(
            string userId,
            [FromBody] UpdateUserStatusRequest request
        )
    {
        // Resolve the authenticated user ID from JWT claims before performing an attributable or protected operation.
        var currentAdminUserId = GetCurrentUserId();

        // Reject the request when the required identity or text value is missing or blank.
        if (string.IsNullOrWhiteSpace(currentAdminUserId))
        {
            // Return HTTP 401 because the authenticated account could not be resolved.
            return UnauthorizedResponse();
        }

        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the update user status workflow to `_adminUserManagementService.UpdateUserStatusAsync`, where the related business rules are enforced.
            var result = await _adminUserManagementService
                .UpdateUserStatusAsync(
                    userId,
                    currentAdminUserId,
                    request,
                    HttpContext.RequestAborted
                );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return OperationFailureResponse(result);
            }

            // Return HTTP 200 with the requested or updated data and the current trace identifier.
            return Ok(
                ApiResponse<AdminUserResponse>.SuccessResponse(
                    AdminUserResponseMapper.ToResponse(result.User!),
                    result.User!.User.IsActive
                        ? "User account activated successfully."
                        : "User account deactivated successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Handle a concurrent update as HTTP 409 so a stale request cannot silently overwrite newer data.
        catch (DbUpdateConcurrencyException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "USER_STATUS_CONFLICT",
                "The user changed while this request was being processed. Refresh and try again."
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "USER_STATUS_UPDATE_FAILED",
                "User status could not be updated. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Changes a staff user role after validating the target role, protected
    // accounts, and role-transition rules.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - PUT /api/admin/users/{userId}/role
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - userId (string): Identity user ID of the account being read or changed.
    // - request (UpdateUserRoleRequest): Validated request DTO populated from the
    // submitted JSON request body.
    //
    // Process:
    // 1. Resolves the authenticated administrator or user ID from JWT claims
    // before performing an attributable or user-specific operation.
    // 2. Delegates the update user role business operation to
    // `_adminUserManagementService.UpdateUserRoleAsync`, which owns the related
    // domain validation and persistence rules.
    // 3. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    // - HTTP 401 when the authenticated user cannot be resolved from the JWT
    // claims.
    //
    // Failure handling:
    // - A concurrent update is converted into HTTP 409 so stale data is not
    // silently overwritten.
    // - A database save failure is converted into a controlled conflict response
    // without exposing persistence details.
    // - Missing authenticated user claims produce HTTP 401 before protected data
    // is changed.
    // - Expected business-rule failures are translated by a shared response-
    // mapping helper.
    [HttpPut("{userId}/role")]
    public async Task<ActionResult<ApiResponse<AdminUserResponse>>>
        UpdateUserRole(
            string userId,
            [FromBody] UpdateUserRoleRequest request
        )
    {
        // Resolve the authenticated user ID from JWT claims before performing an attributable or protected operation.
        var currentAdminUserId = GetCurrentUserId();

        // Reject the request when the required identity or text value is missing or blank.
        if (string.IsNullOrWhiteSpace(currentAdminUserId))
        {
            // Return HTTP 401 because the authenticated account could not be resolved.
            return UnauthorizedResponse();
        }

        // Run the state-changing workflow inside structured exception handling so persistence failures produce safe API responses.
        try
        {
            // Delegate the update user role workflow to `_adminUserManagementService.UpdateUserRoleAsync`, where the related business rules are enforced.
            var result = await _adminUserManagementService
                .UpdateUserRoleAsync(
                    userId,
                    currentAdminUserId,
                    request,
                    HttpContext.RequestAborted
                );

            // Stop when the service reports failure and translate its validation details into the appropriate API error response.
            if (!result.Succeeded)
            {
                // Return the completed helper or endpoint result to the calling code.
                return OperationFailureResponse(result);
            }

            // Return HTTP 200 with the requested or updated data and the current trace identifier.
            return Ok(
                ApiResponse<AdminUserResponse>.SuccessResponse(
                    AdminUserResponseMapper.ToResponse(result.User!),
                    "User role updated successfully.",
                    HttpContext.TraceIdentifier
                )
            );
        }
        // Handle a concurrent update as HTTP 409 so a stale request cannot silently overwrite newer data.
        catch (DbUpdateConcurrencyException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "USER_ROLE_CONFLICT",
                "The user changed while this request was being processed. Refresh and try again."
            );
        }
        // Convert Entity Framework persistence failures into a controlled conflict response without exposing database details.
        catch (DbUpdateException)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return ConflictResponse(
                "USER_ROLE_UPDATE_FAILED",
                "User role could not be updated. Refresh and try again."
            );
        }
    }

    // Purpose:
    // Builds a consistent API error response for the operation failure condition
    // so every calling endpoint returns the same status, code, message, and trace
    // identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (3 call sites).
    //
    // Inputs:
    // - result (AdminUserOperationResult): Service result containing the failure
    // information that must be mapped to an API response.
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
    private ObjectResult OperationFailureResponse(
        AdminUserOperationResult result
    )
    {
        // Return the completed helper or endpoint result to the calling code.
        return result.Failure switch
        {
            // Map the `UserNotFound` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminUserManagementFailure.UserNotFound =>
                UserNotFoundResponse(),

            // Map the `DuplicateEmail` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminUserManagementFailure.DuplicateEmail =>
                ConflictResponse(
                    "DUPLICATE_EMAIL",
                    "An account with this email already exists."
                ),

            // Map the `InvalidStaffRole` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminUserManagementFailure.InvalidStaffRole =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_STAFF_ROLE",
                    Message =
                        "New staff accounts can only be created with MECHANIC or MANAGER role.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `InvalidUserRole` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminUserManagementFailure.InvalidUserRole =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "INVALID_USER_ROLE",
                    Message =
                        "Role must be CUSTOMER, ADMIN, MECHANIC, or MANAGER.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `CannotDeactivateSelf` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminUserManagementFailure.CannotDeactivateSelf =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "CANNOT_DEACTIVATE_SELF",
                    Message = "You cannot deactivate your own account.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `CannotChangeOwnRole` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminUserManagementFailure.CannotChangeOwnRole =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "CANNOT_CHANGE_OWN_ROLE",
                    Message = "You cannot change your own role.",
                    TraceId = HttpContext.TraceIdentifier
                }),

            // Map the `LastActiveAdminProtected` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminUserManagementFailure.LastActiveAdminProtected =>
                ConflictResponse(
                    "LAST_ACTIVE_ADMIN_PROTECTED",
                    "At least one active administrator account must remain."
                ),

            // Map the `MechanicHasActiveBookings` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminUserManagementFailure.MechanicHasActiveBookings =>
                ConflictResponse(
                    "MECHANIC_HAS_ACTIVE_BOOKINGS",
                    "This mechanic has assigned or in-progress bookings and cannot be deactivated or moved to another role."
                ),

            // Map the `MechanicHasServiceCentreAssignments` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminUserManagementFailure.MechanicHasServiceCentreAssignments =>
                ConflictResponse(
                    "MECHANIC_HAS_SERVICE_CENTRE_ASSIGNMENTS",
                    "Remove this mechanic from service-centre assignments before moving them to another role."
                ),

            // Map the `IdentityOperationFailed` domain outcome to its corresponding HTTP status, error code, and safe message.
            AdminUserManagementFailure.IdentityOperationFailed =>
                BadRequest(new ApiErrorResponse
                {
                    Code = "USER_IDENTITY_OPERATION_FAILED",
                    Message = "The user operation could not be completed.",
                    TraceId = HttpContext.TraceIdentifier,
                    Errors = result.Errors?.ToDictionary(
error => error.Key,
error => error.Value
)

                }),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "USER_OPERATION_FAILED",
                    Message = "The user operation could not be completed.",
                    TraceId = HttpContext.TraceIdentifier
                }
            )
        };
    }

    // Purpose:
    // Retrieves the requested user account and its related data, returning a
    // controlled not-found result when no matching record exists.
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
    // Builds a consistent API error response for the user not found condition so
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
    private NotFoundObjectResult UserNotFoundResponse()
    {
        // Return HTTP 404 using the controller's standardized not-found response.
        return NotFound(new ApiErrorResponse
        {
            Code = "USER_NOT_FOUND",
            Message = "User not found.",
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
