using AutoCare.DTOs.MediaAssets;
using AutoCare.Models.Enums;

namespace AutoCare.Services;

// Type overview:
// Defines secure media upload, verification, listing, download, and deletion operations.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface IMediaAssetService
{
    // Purpose:
    // Validates media metadata and owner permissions, creates a pending media record, and
    // returns a short-lived object-storage upload request.
    //
    // Called by:
    // Controllers, background processors, or other services through the IMediaAssetService
    // contract; normally implemented by MediaAssetService.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<MediaAssetOperationResult<MediaUploadRequestResponse>> representing either the
    // successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<MediaAssetOperationResult<MediaUploadRequestResponse>> CreateUploadRequestAsync(
        MediaAssetAccessContext accessContext,
        CreateMediaUploadRequest request,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Confirms that an uploaded object exists and matches the expected size and content type
    // before marking the media asset ready.
    //
    // Called by:
    // Controllers, background processors, or other services through the IMediaAssetService
    // contract; normally implemented by MediaAssetService.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - mediaAssetId: The unique identifier of the media asset record involved in the
    // operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<MediaAssetOperationResult<MediaAssetResponse>> representing either the
    // successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<MediaAssetOperationResult<MediaAssetResponse>> VerifyUploadAsync(
        MediaAssetAccessContext accessContext,
        Guid mediaAssetId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Lists non-deleted media assets for an owner after enforcing role and owner access
    // rules.
    //
    // Called by:
    // Controllers, background processors, or other services through the IMediaAssetService
    // contract; normally implemented by MediaAssetService.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - ownerType: The owner type value required by this operation.
    // - ownerEntityId: The unique identifier of the owner entity record involved in the
    // operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<MediaAssetOperationResult<IReadOnlyList<MediaAssetResponse>>> representing
    // either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<MediaAssetOperationResult<IReadOnlyList<MediaAssetResponse>>> ListByOwnerAsync(
        MediaAssetAccessContext accessContext,
        MediaAssetOwnerType ownerType,
        Guid ownerEntityId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Authorizes access to a ready media asset and returns a short-lived secure
    // object-storage download URL.
    //
    // Called by:
    // Controllers, background processors, or other services through the IMediaAssetService
    // contract; normally implemented by MediaAssetService.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - mediaAssetId: The unique identifier of the media asset record involved in the
    // operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<MediaAssetOperationResult<MediaAssetDownloadUrlResponse>> representing either
    // the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<MediaAssetOperationResult<MediaAssetDownloadUrlResponse>> CreateDownloadUrlAsync(
        MediaAssetAccessContext accessContext,
        Guid mediaAssetId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Marks a media asset deleted and optionally removes the object from storage when an
    // administrator explicitly requests it.
    //
    // Called by:
    // Controllers, background processors, or other services through the IMediaAssetService
    // contract; normally implemented by MediaAssetService.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - mediaAssetId: The unique identifier of the media asset record involved in the
    // operation.
    // - deleteFromStorage: The Boolean value that controls or filters the delete from storage
    // state.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<MediaAssetOperationResult<MediaAssetDeleteResponse>> representing either the
    // successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<MediaAssetOperationResult<MediaAssetDeleteResponse>> SoftDeleteAsync(
        MediaAssetAccessContext accessContext,
        Guid mediaAssetId,
        bool? deleteFromStorage,
        CancellationToken cancellationToken = default
    );
}
