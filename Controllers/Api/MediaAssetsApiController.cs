using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.DTOs.MediaAssets;
using AutoCare.Models.Enums;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

[ApiController]
[Route("api/media-assets")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class MediaAssetsApiController : ControllerBase
{
    private readonly IMediaAssetService _mediaAssetService;

    // Purpose:
    // Initializes MediaAssetsApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates MediaAssetsApiController.
    //
    // Inputs:
    // - mediaAssetService: The injected application abstraction responsible for its related workflow or external integration.
    //
    // Process:
    // 1. Stores the dependencies supplied by ASP.NET Core dependency injection so later request handlers can reuse them.
    //
    // Returns:
    // - A fully initialized controller instance ready to process requests.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    public MediaAssetsApiController(IMediaAssetService mediaAssetService)
    {
        // Step: Retain the media asset service dependency so later controller operations can use it through dependency injection.
        _mediaAssetService = mediaAssetService;
    }

    // Purpose:
    // Creates a secure media-upload request after validating the owner type, owner record, file metadata, and caller permissions.
    //
    // Called by:
    // The POST /api/media-assets/create-upload-request endpoint. The controller requires an authenticated caller.
    //
    // Inputs:
    // - request: The request DTO containing the values submitted by the API caller.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Delegates the main business operation to the relevant application service instead of placing domain logic in the controller.
    // 3. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - An HTTP result containing the requested data or operation outcome.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpPost("create-upload-request")]
    public async Task<ActionResult<ApiResponse<MediaUploadRequestResponse>>> CreateUploadRequest(
        [FromBody] CreateMediaUploadRequest request
    )
    {
        var accessContext = GetAccessContext();
        // Step: Stop when the required record or value could not be found.
        if (accessContext is null)
        {
            return UnauthenticatedResponse();
        }

        // Step: Delegate the create upload request operation to media asset service, which owns the related business rules.
        var result = await _mediaAssetService.CreateUploadRequestAsync(
            accessContext,
            request,
            HttpContext.RequestAborted
        );

        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return result.Succeeded
            ? StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<MediaUploadRequestResponse>.SuccessResponse(
                    result.Value!,
                    "Short-lived S3 upload URL created successfully.",
                    HttpContext.TraceIdentifier
                )
            )
            : ToFailureResponse<MediaUploadRequestResponse>(result.Failure);
    }

    // Purpose:
    // Verifies that a previously requested media upload completed successfully before the asset becomes available to application workflows.
    //
    // Called by:
    // The POST /api/media-assets/{mediaAssetId:guid}/verify-upload endpoint. The controller requires an authenticated caller.
    //
    // Inputs:
    // - mediaAssetId: The unique identifier used to locate or scope the relevant media asset record.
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
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpPost("{mediaAssetId:guid}/verify-upload")]
    public async Task<ActionResult<ApiResponse<MediaAssetResponse>>> VerifyUpload(Guid mediaAssetId)
    {
        var accessContext = GetAccessContext();
        // Step: Stop when the required record or value could not be found.
        if (accessContext is null)
        {
            return UnauthenticatedResponse();
        }

        // Step: Delegate the verify upload operation to media asset service, which owns the related business rules.
        var result = await _mediaAssetService.VerifyUploadAsync(
            accessContext,
            mediaAssetId,
            HttpContext.RequestAborted
        );

        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return result.Succeeded
            ? Ok(ApiResponse<MediaAssetResponse>.SuccessResponse(
                result.Value!,
                "S3 object verified and media asset marked Available.",
                HttpContext.TraceIdentifier
            ))
            : ToFailureResponse<MediaAssetResponse>(result.Failure);
    }

    // Purpose:
    // Lists media assets associated with a specified owner after enforcing owner and role-based access rules.
    //
    // Called by:
    // The GET /api/media-assets endpoint. The controller requires an authenticated caller.
    //
    // Inputs:
    // - ownerType: The owner type value supplied by model binding or the calling method.
    // - ownerEntityId: The unique identifier used to locate or scope the relevant owner entity record.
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
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    // - Submitted data is missing, malformed, or violates a validation rule.
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MediaAssetResponse>>>> ListByOwner(
        [FromQuery] MediaAssetOwnerType? ownerType,
        [FromQuery] Guid ownerEntityId
    )
    {
        var accessContext = GetAccessContext();
        // Step: Stop when the required record or value could not be found.
        if (accessContext is null)
        {
            return UnauthenticatedResponse();
        }
        // Step: Stop when the required record or value could not be found.
        if (ownerType is null)
        {
            return BadRequestResponse<IReadOnlyList<MediaAssetResponse>>(
                "OWNER_TYPE_REQUIRED",
                "ownerType is required."
            );
        }

        // Step: Delegate the list by owner operation to media asset service, which owns the related business rules.
        var result = await _mediaAssetService.ListByOwnerAsync(
            accessContext,
            ownerType.Value,
            ownerEntityId,
            HttpContext.RequestAborted
        );

        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return result.Succeeded
            ? Ok(ApiResponse<IReadOnlyList<MediaAssetResponse>>.SuccessResponse(
                result.Value!,
                "Media assets retrieved successfully.",
                HttpContext.TraceIdentifier
            ))
            : ToFailureResponse<IReadOnlyList<MediaAssetResponse>>(result.Failure);
    }

    // Purpose:
    // Creates a short-lived secure download URL after confirming that the current user is allowed to access the media asset.
    //
    // Called by:
    // The GET /api/media-assets/{mediaAssetId:guid}/secure-download-url endpoint. The controller requires an authenticated caller.
    //
    // Inputs:
    // - mediaAssetId: The unique identifier used to locate or scope the relevant media asset record.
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
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpGet("{mediaAssetId:guid}/secure-download-url")]
    public async Task<ActionResult<ApiResponse<MediaAssetDownloadUrlResponse>>> CreateSecureDownloadUrl(
        Guid mediaAssetId
    )
    {
        var accessContext = GetAccessContext();
        // Step: Stop when the required record or value could not be found.
        if (accessContext is null)
        {
            return UnauthenticatedResponse();
        }

        // Step: Delegate the create download url operation to media asset service, which owns the related business rules.
        var result = await _mediaAssetService.CreateDownloadUrlAsync(
            accessContext,
            mediaAssetId,
            HttpContext.RequestAborted
        );

        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return result.Succeeded
            ? Ok(ApiResponse<MediaAssetDownloadUrlResponse>.SuccessResponse(
                result.Value!,
                "Short-lived S3 download URL created successfully.",
                HttpContext.TraceIdentifier
            ))
            : ToFailureResponse<MediaAssetDownloadUrlResponse>(result.Failure);
    }

    // Purpose:
    // Soft-deletes a media asset after confirming access, preserving its database record while preventing normal use.
    //
    // Called by:
    // The DELETE /api/media-assets/{mediaAssetId:guid} endpoint. The controller requires an authenticated caller.
    //
    // Inputs:
    // - mediaAssetId: The unique identifier used to locate or scope the relevant media asset record.
    // - deleteFromStorage: The delete from storage value supplied by model binding or the calling method.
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
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [HttpDelete("{mediaAssetId:guid}")]
    public async Task<ActionResult<ApiResponse<MediaAssetDeleteResponse>>> SoftDelete(
        Guid mediaAssetId,
        [FromQuery] bool? deleteFromStorage
    )
    {
        var accessContext = GetAccessContext();
        // Step: Stop when the required record or value could not be found.
        if (accessContext is null)
        {
            return UnauthenticatedResponse();
        }

        // Step: Delegate the soft delete operation to media asset service, which owns the related business rules.
        var result = await _mediaAssetService.SoftDeleteAsync(
            accessContext,
            mediaAssetId,
            deleteFromStorage,
            HttpContext.RequestAborted
        );

        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return result.Succeeded
            ? Ok(ApiResponse<MediaAssetDeleteResponse>.SuccessResponse(
                result.Value!,
                "Media asset deleted successfully.",
                HttpContext.TraceIdentifier
            ))
            : ToFailureResponse<MediaAssetDeleteResponse>(result.Failure);
    }

    // Purpose:
    // Builds the media-access context used to enforce owner and role-based permissions for media operations.
    //
    // Called by:
    // Other methods in MediaAssetsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Resolves the authenticated user or access context before protected data is read or changed.
    // 2. Normalizes and validates submitted values before they reach persistence or external services.
    //
    // Returns:
    // - A MediaAssetAccessContext? used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private MediaAssetAccessContext? GetAccessContext()
    {
        // Step: Resolve the authenticated user before accessing user-specific data.
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        // Step: Confirm the authenticated user can be identified before accessing protected data.
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        // Step: Return the completed result object to the caller.
        return new MediaAssetAccessContext
        {
            UserId = userId,
            IsCustomer = User.IsInRole(AppRoles.Customer),
            IsMechanic = User.IsInRole(AppRoles.Mechanic),
            IsManager = User.IsInRole(AppRoles.Manager),
            IsAdmin = User.IsInRole(AppRoles.Admin)
        };
    }

    // Purpose:
    // Builds the standard HTTP 401 response returned when media access cannot be associated with an authenticated user.
    //
    // Called by:
    // Other methods in MediaAssetsApiController; this helper is not exposed as a separate HTTP endpoint.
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
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private UnauthorizedObjectResult UnauthenticatedResponse() => Unauthorized(new ApiErrorResponse
    {
        Code = "UNAUTHENTICATED",
        Message = "Authentication is required.",
        TraceId = HttpContext.TraceIdentifier
    });

    // Purpose:
    // Executes the t operation and returns the result required by the calling workflow.
    //
    // Called by:
    // Other methods in MediaAssetsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - failure: The failure value supplied by model binding or the calling method.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A ActionResult<ApiResponse< used by the calling controller method.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    // - Submitted data is missing, malformed, or violates a validation rule.
    // - The requested state change conflicts with current data or another request updated the record first.
    private ActionResult<ApiResponse<T>> ToFailureResponse<T>(MediaAssetFailure failure)
    {
        // Step: Return the calculated or mapped value to the calling method without exposing unrelated internal state.
        return failure switch
        {
            MediaAssetFailure.InvalidRequest => BadRequestResponse<T>(
                "INVALID_MEDIA_REQUEST",
                "The media request is invalid or uses an unsupported file type, file size, owner type, or purpose."
            ),
            MediaAssetFailure.OwnerNotFound => NotFoundResponse<T>(
                "MEDIA_OWNER_NOT_FOUND",
                "The related owner record was not found."
            ),
            MediaAssetFailure.MediaAssetNotFound => NotFoundResponse<T>(
                "MEDIA_ASSET_NOT_FOUND",
                "Media asset not found."
            ),
            MediaAssetFailure.AccessDenied => StatusCode(
                StatusCodes.Status403Forbidden,
                new ApiErrorResponse
                {
                    Code = "MEDIA_ACCESS_DENIED",
                    Message = "You are not allowed to access media for this record.",
                    TraceId = HttpContext.TraceIdentifier
                }
            ),
            MediaAssetFailure.MediaAssetAlreadyDeleted => ConflictResponse<T>(
                "MEDIA_ASSET_DELETED",
                "This media asset has already been deleted."
            ),
            MediaAssetFailure.MediaAssetNotReady => ConflictResponse<T>(
                "MEDIA_ASSET_NOT_AVAILABLE",
                "This media asset is not available for this operation."
            ),
            MediaAssetFailure.UploadedObjectNotFound => ConflictResponse<T>(
                "UPLOADED_OBJECT_NOT_FOUND",
                "The object is not present in S3 yet. Complete the upload and try verification again."
            ),
            MediaAssetFailure.UploadedObjectMetadataMismatch => StatusCode(
                StatusCodes.Status422UnprocessableEntity,
                new ApiErrorResponse
                {
                    Code = "UPLOADED_OBJECT_METADATA_MISMATCH",
                    Message = "The uploaded object did not match the approved content type or size and was rejected.",
                    TraceId = HttpContext.TraceIdentifier
                }
            ),
            MediaAssetFailure.StorageNotConfigured => StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new ApiErrorResponse
                {
                    Code = "MEDIA_STORAGE_NOT_CONFIGURED",
                    Message = "Media storage is not configured for this environment.",
                    TraceId = HttpContext.TraceIdentifier
                }
            ),
            MediaAssetFailure.StorageOperationFailed => StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new ApiErrorResponse
                {
                    Code = "MEDIA_STORAGE_UNAVAILABLE",
                    Message = "Media storage is temporarily unavailable. Try again later.",
                    TraceId = HttpContext.TraceIdentifier
                }
            ),
            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "MEDIA_OPERATION_FAILED",
                    Message = "The media operation could not be completed.",
                    TraceId = HttpContext.TraceIdentifier
                }
            )
        };
    }

    // Purpose:
    // Executes the t operation and returns the result required by the calling workflow.
    //
    // Called by:
    // Other methods in MediaAssetsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - code: A value used to construct the controlled error response shown to the caller.
    // - message: A value used to construct the controlled error response shown to the caller.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A ActionResult<ApiResponse< used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private ActionResult<ApiResponse<T>> BadRequestResponse<T>(string code, string message) =>
        BadRequest(new ApiErrorResponse
        {
            Code = code,
            Message = message,
            TraceId = HttpContext.TraceIdentifier
        });

    // Purpose:
    // Executes the t operation and returns the result required by the calling workflow.
    //
    // Called by:
    // Other methods in MediaAssetsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - code: A value used to construct the controlled error response shown to the caller.
    // - message: A value used to construct the controlled error response shown to the caller.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A ActionResult<ApiResponse< used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private ActionResult<ApiResponse<T>> NotFoundResponse<T>(string code, string message) =>
        NotFound(new ApiErrorResponse
        {
            Code = code,
            Message = message,
            TraceId = HttpContext.TraceIdentifier
        });

    // Purpose:
    // Executes the t operation and returns the result required by the calling workflow.
    //
    // Called by:
    // Other methods in MediaAssetsApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - code: A value used to construct the controlled error response shown to the caller.
    // - message: A value used to construct the controlled error response shown to the caller.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by its caller without changing unrelated application state.
    //
    // Returns:
    // - A ActionResult<ApiResponse< used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private ActionResult<ApiResponse<T>> ConflictResponse<T>(string code, string message) =>
        Conflict(new ApiErrorResponse
        {
            Code = code,
            Message = message,
            TraceId = HttpContext.TraceIdentifier
        });
}
