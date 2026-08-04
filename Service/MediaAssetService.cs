using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using AutoCare.Configuration;
using AutoCare.Data;
using AutoCare.DTOs.MediaAssets;
using AutoCare.Infrastructure;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Net;

namespace AutoCare.Services;

// Type overview:
// Implements secure media upload, verification, listing, download, deletion, owner
// authorization, purpose authorization, object-storage interaction, and metadata validation.
public sealed class MediaAssetService : IMediaAssetService
{
    private static readonly ActivitySource ActivitySource = new("AutoCare.MediaAssets");

    private static readonly IReadOnlyDictionary<string, string> ContentTypeExtensions =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["image/jpeg"] = ".jpg",
            ["image/png"] = ".png",
            ["image/webp"] = ".webp",
            ["application/pdf"] = ".pdf"
        };

    private readonly ApplicationDbContext _context;
    private readonly IAmazonS3ClientFactory _s3ClientFactory;
    private readonly S3StorageOptions _options;
    private readonly ILogger<MediaAssetService> _logger;

    // Purpose:
    // Initializes MediaAssetService and retains the injected dependencies required to perform
    // its work. Implements secure media upload, verification, listing, download, deletion,
    // owner authorization, purpose authorization, object-storage interaction, and metadata
    // validation.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates MediaAssetService.
    //
    // Inputs:
    // - context: The Entity Framework Core database context used for AutoCare queries and
    // persistence.
    // - s3ClientFactory: The s3 client factory value required by this operation.
    // - options: The strongly typed configuration values supplied by ASP.NET Core options.
    // - logger: An injected application abstraction responsible for the related workflow or
    // external integration.
    //
    // Process:
    // 1. Stores dependencies supplied by ASP.NET Core dependency injection so later
    // operations can reuse the configured database, Identity, notification, email, logging,
    // or storage components.
    //
    // Returns:
    // - A fully initialized MediaAssetService instance ready to execute service operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public MediaAssetService(
        ApplicationDbContext context,
        IAmazonS3ClientFactory s3ClientFactory,
        IOptions<S3StorageOptions> options,
        ILogger<MediaAssetService> logger
    )
    {
        // Step: Retain the injected context dependency so later operations can reuse the
        // configured component.
        _context = context;
        // Step: Retain the injected s3 client factory dependency so later operations can
        // reuse the configured component.
        _s3ClientFactory = s3ClientFactory;
        _options = options.Value;
        // Step: Retain the injected logger dependency so later operations can reuse the
        // configured component.
        _logger = logger;
    }

    // Purpose:
    // Validates media metadata and owner permissions, creates a pending media record, and
    // returns a short-lived object-storage upload request.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IMediaAssetService abstraction.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Interacts with object storage only after metadata and access rules have been
    // validated, and converts storage failures into stable service outcomes.
    // 5. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 6. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 7. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<MediaAssetOperationResult<MediaUploadRequestResponse>> representing either the
    // successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    // - Object-storage configuration, connectivity, metadata, or missing-object failures are
    // converted into media failure codes where handled.
    public async Task<MediaAssetOperationResult<MediaUploadRequestResponse>> CreateUploadRequestAsync(
        MediaAssetAccessContext accessContext,
        CreateMediaUploadRequest request,
        CancellationToken cancellationToken = default
    )
    {
        using var activity = ActivitySource.StartActivity("media.create_upload_request");

        if (!IsStorageAvailable())
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaUploadRequestResponse>.Failed(
                MediaAssetFailure.StorageNotConfigured
            );
        }

        var validationFailure = ValidateCreateRequest(request);
        if (validationFailure != MediaAssetFailure.None)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaUploadRequestResponse>.Failed(validationFailure);
        }

        var ownerAuthorization = await AuthorizeOwnerAsync(
            accessContext,
            request.OwnerType,
            request.OwnerEntityId,
            MediaOwnerAction.Create,
            cancellationToken
        );
        if (ownerAuthorization != MediaAssetFailure.None)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaUploadRequestResponse>.Failed(ownerAuthorization);
        }

        var purposeAuthorization = await AuthorizeCreatePurposeAsync(
            accessContext,
            request.OwnerType,
            request.OwnerEntityId,
            request.Purpose,
            cancellationToken
        );
        if (purposeAuthorization != MediaAssetFailure.None)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaUploadRequestResponse>.Failed(
                purposeAuthorization
            );
        }

        var now = DateTimeOffset.UtcNow;
        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var normalizedContentType = NormalizeContentType(request.ContentType);
        var mediaAsset = new MediaAsset
        {
            MediaAssetId = Guid.NewGuid(),
            OwnerType = request.OwnerType,
            OwnerEntityId = request.OwnerEntityId,
            UploadedByUserId = accessContext.UserId,
            OriginalFileName = NormalizeFileName(request.OriginalFileName),
            ContentType = normalizedContentType,
            FileSizeBytes = request.FileSizeBytes,
            Purpose = request.Purpose,
            Status = MediaAssetStatus.PendingUpload,
            CreatedAt = now,
            UpdatedAt = now
        };
        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        mediaAsset.ObjectKey = BuildObjectKey(
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            mediaAsset.OwnerType,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            mediaAsset.OwnerEntityId,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            mediaAsset.MediaAssetId,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            mediaAsset.ContentType
        );

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        _context.MediaAssets.Add(mediaAsset);
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        var expiresAt = DateTimeOffset.UtcNow.AddSeconds(_options.PresignedUploadExpirySeconds);
        try
        {
            var s3Client = _s3ClientFactory.CreateClient();

            var uploadUrl = s3Client.GetPreSignedURL(new GetPreSignedUrlRequest
            {
                BucketName = _options.BucketName,
                Key = mediaAsset.ObjectKey,
                Verb = HttpVerb.PUT,
                ContentType = mediaAsset.ContentType,
                Expires = expiresAt.UtcDateTime
            });


            activity?.SetTag("media.asset_id", mediaAsset.MediaAssetId.ToString());
            activity?.SetTag("media.owner_type", mediaAsset.OwnerType.ToString());
            activity?.SetTag("media.operation", "presign_put");

            _logger.LogInformation(
                "Media upload URL issued. MediaAssetId: {MediaAssetId}; OwnerType: {OwnerType}; OwnerEntityId: {OwnerEntityId}; UploadedByUserId: {UploadedByUserId}; ExpiresAt: {ExpiresAt}",
                mediaAsset.MediaAssetId,
                mediaAsset.OwnerType,
                mediaAsset.OwnerEntityId,
                accessContext.UserId,
                expiresAt
            );

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaUploadRequestResponse>.Success(
                new MediaUploadRequestResponse
                {
                    MediaAsset = ToResponse(mediaAsset),
                    UploadUrl = uploadUrl,
                    ExpiresAt = expiresAt,
                    RequiredHeaders = new Dictionary<string, string>
                    {
                        ["Content-Type"] = mediaAsset.ContentType
                    }
                }
            );
        }
        catch (Exception exception) when (IsStorageException(exception))
        {
            await MarkAsFailedAsync(mediaAsset, cancellationToken);
            LogStorageFailure(exception, "presign upload URL", mediaAsset.MediaAssetId);
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaUploadRequestResponse>.Failed(
                MediaAssetFailure.StorageOperationFailed
            );
        }
    }

    // Purpose:
    // Confirms that an uploaded object exists and matches the expected size and content type
    // before marking the media asset ready.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IMediaAssetService abstraction.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - mediaAssetId: The unique identifier of the media asset record involved in the
    // operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 5. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 6. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<MediaAssetOperationResult<MediaAssetResponse>> representing either the
    // successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    // - Object-storage configuration, connectivity, metadata, or missing-object failures are
    // converted into media failure codes where handled.
    public async Task<MediaAssetOperationResult<MediaAssetResponse>> VerifyUploadAsync(
        MediaAssetAccessContext accessContext,
        Guid mediaAssetId,
        CancellationToken cancellationToken = default
    )
    {
        using var activity = ActivitySource.StartActivity("media.verify_upload");

        if (!IsStorageAvailable())
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetResponse>.Failed(
                MediaAssetFailure.StorageNotConfigured
            );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var mediaAsset = await _context.MediaAssets.FirstOrDefaultAsync(
            asset => asset.MediaAssetId == mediaAssetId,
            cancellationToken
        );
        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (mediaAsset is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetResponse>.Failed(
                MediaAssetFailure.MediaAssetNotFound
            );
        }
        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (IsDeleted(mediaAsset))
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetResponse>.Failed(
                MediaAssetFailure.MediaAssetAlreadyDeleted
            );
        }

        var authorization = await AuthorizeAssetAsync(
            accessContext,
            mediaAsset,
            MediaOwnerAction.Verify,
            cancellationToken
        );
        if (authorization != MediaAssetFailure.None)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetResponse>.Failed(authorization);
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (mediaAsset.Status == MediaAssetStatus.Available)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetResponse>.Success(ToResponse(mediaAsset));
        }
        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (mediaAsset.Status != MediaAssetStatus.PendingUpload)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetResponse>.Failed(
                MediaAssetFailure.MediaAssetNotReady
            );
        }

        try
        {
            var s3Client = _s3ClientFactory.CreateClient();
            var metadata = await s3Client.GetObjectMetadataAsync(
                new GetObjectMetadataRequest
                {
                    BucketName = _options.BucketName,
                    Key = mediaAsset.ObjectKey
                },
                cancellationToken
            );

            // Step: Normalize the submitted value before uniqueness checks, comparisons, or
            // persistence.
            var actualContentType = NormalizeContentType(metadata.Headers.ContentType);
            var actualFileSize = metadata.Headers.ContentLength;
            if (!string.Equals(actualContentType, mediaAsset.ContentType, StringComparison.OrdinalIgnoreCase) ||
                actualFileSize != mediaAsset.FileSizeBytes ||
                actualFileSize <= 0 ||
                actualFileSize > _options.MaxUploadBytes)
            {
                await DeleteInvalidObjectAndMarkFailedAsync(mediaAsset, cancellationToken);

                _logger.LogWarning(
                    "Media upload rejected during verification. MediaAssetId: {MediaAssetId}; ExpectedContentType: {ExpectedContentType}; ActualContentType: {ActualContentType}; ExpectedBytes: {ExpectedBytes}; ActualBytes: {ActualBytes}",
                    mediaAsset.MediaAssetId,
                    mediaAsset.ContentType,
                    actualContentType,
                    mediaAsset.FileSizeBytes,
                    actualFileSize
                );

                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return MediaAssetOperationResult<MediaAssetResponse>.Failed(
                    // Step: Persist the validated entity changes through the current Entity
                    // Framework unit of work.
                    MediaAssetFailure.UploadedObjectMetadataMismatch
                );
            }

            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            mediaAsset.Status = MediaAssetStatus.Available;
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            mediaAsset.UploadedAt = DateTimeOffset.UtcNow;
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            mediaAsset.UpdatedAt = DateTimeOffset.UtcNow;
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            await _context.SaveChangesAsync(cancellationToken);

            activity?.SetTag("media.asset_id", mediaAsset.MediaAssetId.ToString());
            activity?.SetTag("media.owner_type", mediaAsset.OwnerType.ToString());
            activity?.SetTag("media.operation", "verify_upload");

            _logger.LogInformation(
                "Media upload verified. MediaAssetId: {MediaAssetId}; OwnerType: {OwnerType}; OwnerEntityId: {OwnerEntityId}",
                mediaAsset.MediaAssetId,
                mediaAsset.OwnerType,
                mediaAsset.OwnerEntityId
            );

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetResponse>.Success(ToResponse(mediaAsset));
        }
        catch (AmazonS3Exception exception) when (IsObjectNotFound(exception))
        {
            _logger.LogInformation(
                "Media verification found no object yet. MediaAssetId: {MediaAssetId}",
                mediaAsset.MediaAssetId
            );
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetResponse>.Failed(
                MediaAssetFailure.UploadedObjectNotFound
            );
        }
        catch (Exception exception) when (IsStorageException(exception))
        {
            LogStorageFailure(exception, "verify upload", mediaAsset.MediaAssetId);
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetResponse>.Failed(
                MediaAssetFailure.StorageOperationFailed
            );
        }
    }

    // Purpose:
    // Lists non-deleted media assets for an owner after enforcing role and owner access
    // rules.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IMediaAssetService abstraction.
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
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<MediaAssetOperationResult<IReadOnlyList<MediaAssetResponse>>> representing
    // either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    public async Task<MediaAssetOperationResult<IReadOnlyList<MediaAssetResponse>>> ListByOwnerAsync(
        MediaAssetAccessContext accessContext,
        MediaAssetOwnerType ownerType,
        Guid ownerEntityId,
        CancellationToken cancellationToken = default
    )
    {
        if (!Enum.IsDefined(ownerType) || ownerEntityId == Guid.Empty)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<IReadOnlyList<MediaAssetResponse>>.Failed(
                MediaAssetFailure.InvalidRequest
            );
        }

        var authorization = await AuthorizeOwnerAsync(
            accessContext,
            ownerType,
            ownerEntityId,
            MediaOwnerAction.Read,
            cancellationToken
        );
        if (authorization != MediaAssetFailure.None)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<IReadOnlyList<MediaAssetResponse>>.Failed(authorization);
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var assets = await _context.MediaAssets
            .AsNoTracking()
            .Where(asset =>
                asset.OwnerType == ownerType &&
                asset.OwnerEntityId == ownerEntityId &&
                asset.Status != MediaAssetStatus.Deleted &&
                asset.DeletedAt == null
            )
            .OrderByDescending(asset => asset.CreatedAt)
            .Select(asset => new MediaAssetResponse
            {
                MediaAssetId = asset.MediaAssetId,
                OwnerType = asset.OwnerType,
                OwnerEntityId = asset.OwnerEntityId,
                Purpose = asset.Purpose,
                Status = asset.Status,
                OriginalFileName = asset.OriginalFileName,
                ContentType = asset.ContentType,
                FileSizeBytes = asset.FileSizeBytes,
                UploadedAt = asset.UploadedAt,
                CreatedAt = asset.CreatedAt,
                UpdatedAt = asset.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return MediaAssetOperationResult<IReadOnlyList<MediaAssetResponse>>.Success(assets);
    }

    // Purpose:
    // Authorizes access to a ready media asset and returns a short-lived secure
    // object-storage download URL.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IMediaAssetService abstraction.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - mediaAssetId: The unique identifier of the media asset record involved in the
    // operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Interacts with object storage only after metadata and access rules have been
    // validated, and converts storage failures into stable service outcomes.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<MediaAssetOperationResult<MediaAssetDownloadUrlResponse>> representing either
    // the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Object-storage configuration, connectivity, metadata, or missing-object failures are
    // converted into media failure codes where handled.
    public async Task<MediaAssetOperationResult<MediaAssetDownloadUrlResponse>> CreateDownloadUrlAsync(
        MediaAssetAccessContext accessContext,
        Guid mediaAssetId,
        CancellationToken cancellationToken = default
    )
    {
        using var activity = ActivitySource.StartActivity("media.create_download_url");

        if (!IsStorageAvailable())
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetDownloadUrlResponse>.Failed(
                MediaAssetFailure.StorageNotConfigured
            );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var mediaAsset = await _context.MediaAssets.AsNoTracking().FirstOrDefaultAsync(
            asset => asset.MediaAssetId == mediaAssetId,
            cancellationToken
        );
        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (mediaAsset is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetDownloadUrlResponse>.Failed(
                MediaAssetFailure.MediaAssetNotFound
            );
        }
        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (IsDeleted(mediaAsset))
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetDownloadUrlResponse>.Failed(
                MediaAssetFailure.MediaAssetAlreadyDeleted
            );
        }
        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (mediaAsset.Status != MediaAssetStatus.Available)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetDownloadUrlResponse>.Failed(
                MediaAssetFailure.MediaAssetNotReady
            );
        }

        var authorization = await AuthorizeOwnerAsync(
            accessContext,
            mediaAsset.OwnerType,
            mediaAsset.OwnerEntityId,
            MediaOwnerAction.Read,
            cancellationToken
        );
        if (authorization != MediaAssetFailure.None)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetDownloadUrlResponse>.Failed(authorization);
        }

        try
        {
            var expiresAt = DateTimeOffset.UtcNow.AddSeconds(_options.PresignedDownloadExpirySeconds);
            var s3Client = _s3ClientFactory.CreateClient();
            var downloadUrl = s3Client.GetPreSignedURL(new GetPreSignedUrlRequest
            {
                BucketName = _options.BucketName,
                Key = mediaAsset.ObjectKey,
                Verb = HttpVerb.GET,
                Expires = expiresAt.UtcDateTime,
                ResponseHeaderOverrides = new ResponseHeaderOverrides
                {
                    ContentDisposition = $"attachment; filename=\"{EscapeContentDispositionFileName(mediaAsset.OriginalFileName)}\"",
                    ContentType = mediaAsset.ContentType
                }
            });

            activity?.SetTag("media.asset_id", mediaAsset.MediaAssetId.ToString());
            activity?.SetTag("media.owner_type", mediaAsset.OwnerType.ToString());
            activity?.SetTag("media.operation", "presign_get");

            _logger.LogInformation(
                "Media download URL issued. MediaAssetId: {MediaAssetId}; RequestedByUserId: {RequestedByUserId}; ExpiresAt: {ExpiresAt}",
                mediaAsset.MediaAssetId,
                accessContext.UserId,
                expiresAt
            );

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetDownloadUrlResponse>.Success(
                new MediaAssetDownloadUrlResponse
                {
                    MediaAssetId = mediaAsset.MediaAssetId,
                    FileName = mediaAsset.OriginalFileName,
                    ContentType = mediaAsset.ContentType,
                    DownloadUrl = downloadUrl,
                    ExpiresAt = expiresAt
                }
            );
        }
        catch (Exception exception) when (IsStorageException(exception))
        {
            LogStorageFailure(exception, "presign download URL", mediaAsset.MediaAssetId);
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetDownloadUrlResponse>.Failed(
                MediaAssetFailure.StorageOperationFailed
            );
        }
    }

    // Purpose:
    // Marks a media asset deleted and optionally removes the object from storage when an
    // administrator explicitly requests it.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IMediaAssetService abstraction.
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
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 4. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<MediaAssetOperationResult<MediaAssetDeleteResponse>> representing either the
    // successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    // - Object-storage configuration, connectivity, metadata, or missing-object failures are
    // converted into media failure codes where handled.
    public async Task<MediaAssetOperationResult<MediaAssetDeleteResponse>> SoftDeleteAsync(
        MediaAssetAccessContext accessContext,
        Guid mediaAssetId,
        bool? deleteFromStorage,
        CancellationToken cancellationToken = default
    )
    {
        using var activity = ActivitySource.StartActivity("media.soft_delete");

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var mediaAsset = await _context.MediaAssets.FirstOrDefaultAsync(
            asset => asset.MediaAssetId == mediaAssetId,
            cancellationToken
        );
        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (mediaAsset is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetDeleteResponse>.Failed(
                MediaAssetFailure.MediaAssetNotFound
            );
        }
        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (IsDeleted(mediaAsset))
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetDeleteResponse>.Failed(
                MediaAssetFailure.MediaAssetAlreadyDeleted
            );
        }

        var authorization = await AuthorizeAssetAsync(
            accessContext,
            mediaAsset,
            MediaOwnerAction.Delete,
            cancellationToken
        );
        if (authorization != MediaAssetFailure.None)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MediaAssetOperationResult<MediaAssetDeleteResponse>.Failed(authorization);
        }

        // Only an administrator may override the default object-deletion policy.
        var shouldDeleteFromStorage = accessContext.IsAdmin && deleteFromStorage.HasValue
            ? deleteFromStorage.Value
            : _options.DeleteObjectOnSoftDelete;

        if (shouldDeleteFromStorage)
        {
            if (!IsStorageAvailable())
            {
                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return MediaAssetOperationResult<MediaAssetDeleteResponse>.Failed(
                    MediaAssetFailure.StorageNotConfigured
                );
            }

            try
            {
                var s3Client = _s3ClientFactory.CreateClient();
                await s3Client.DeleteObjectAsync(
                    new DeleteObjectRequest
                    {
                        BucketName = _options.BucketName,
                        Key = mediaAsset.ObjectKey
                    },
                    cancellationToken
                );
            }
            catch (Exception exception) when (IsStorageException(exception))
            {
                LogStorageFailure(exception, "delete S3 object", mediaAsset.MediaAssetId);
                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return MediaAssetOperationResult<MediaAssetDeleteResponse>.Failed(
                    MediaAssetFailure.StorageOperationFailed
                );
            }
        }

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        var deletedAt = DateTimeOffset.UtcNow;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        mediaAsset.Status = MediaAssetStatus.Deleted;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        mediaAsset.DeletedAt = deletedAt;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        mediaAsset.UpdatedAt = deletedAt;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        activity?.SetTag("media.asset_id", mediaAsset.MediaAssetId.ToString());
        activity?.SetTag("media.owner_type", mediaAsset.OwnerType.ToString());
        activity?.SetTag("media.operation", "soft_delete");

        _logger.LogInformation(
            "Media asset soft-deleted. MediaAssetId: {MediaAssetId}; DeletedFromStorage: {DeletedFromStorage}; RequestedByUserId: {RequestedByUserId}",
            mediaAsset.MediaAssetId,
            shouldDeleteFromStorage,
            accessContext.UserId
        );

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return MediaAssetOperationResult<MediaAssetDeleteResponse>.Success(
            new MediaAssetDeleteResponse
            {
                MediaAssetId = mediaAsset.MediaAssetId,
                DeletedFromStorage = shouldDeleteFromStorage,
                DeletedAt = deletedAt
            }
        );
    }

    // Purpose:
    // Loads a media asset and enforces deletion, readiness, owner, and role rules for the
    // requested operation.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - mediaAsset: The media asset value required by this operation.
    // - action: The action value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous MediaAssetFailure value used by the calling controller, background
    // task, or service.
    //
    // Expected failure cases:
    // - The current user or role is not permitted to access the owner, record, purpose, or
    // state transition.
    private async Task<MediaAssetFailure> AuthorizeAssetAsync(
        MediaAssetAccessContext accessContext,
        MediaAsset mediaAsset,
        MediaOwnerAction action,
        CancellationToken cancellationToken
    )
    {
        // Step: Enforce ownership, role, or assignment boundaries before exposing or changing
        // protected data.
        if (!accessContext.IsAdmin &&
            (action is MediaOwnerAction.Verify or MediaOwnerAction.Delete) &&
            mediaAsset.UploadedByUserId != accessContext.UserId)
        {
            return MediaAssetFailure.AccessDenied;
        }

        return await AuthorizeOwnerAsync(
            accessContext,
            mediaAsset.OwnerType,
            mediaAsset.OwnerEntityId,
            action,
            cancellationToken
        );
    }

    // Purpose:
    // Checks whether the caller may access the supplied owner type and owner ID.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - ownerType: The owner type value required by this operation.
    // - ownerEntityId: The unique identifier of the owner entity record involved in the
    // operation.
    // - action: The action value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous MediaAssetFailure value used by the calling controller, background
    // task, or service.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - The current user or role is not permitted to access the owner, record, purpose, or
    // state transition.
    private async Task<MediaAssetFailure> AuthorizeOwnerAsync(
        MediaAssetAccessContext accessContext,
        MediaAssetOwnerType ownerType,
        Guid ownerEntityId,
        MediaOwnerAction action,
        CancellationToken cancellationToken
    )
    {
        if (!Enum.IsDefined(ownerType) || ownerEntityId == Guid.Empty)
        {
            return MediaAssetFailure.InvalidRequest;
        }

        if (accessContext.IsAdmin)
        {
            return await OwnerExistsAsync(ownerType, ownerEntityId, cancellationToken)
                ? MediaAssetFailure.None
                : MediaAssetFailure.OwnerNotFound;
        }

        if (accessContext.IsManager)
        {
            // Step: Enforce ownership, role, or assignment boundaries before exposing or
            // changing protected data.
            if (action != MediaOwnerAction.Read)
            {
                return MediaAssetFailure.AccessDenied;
            }

            return await OwnerExistsAsync(ownerType, ownerEntityId, cancellationToken)
                ? MediaAssetFailure.None
                : MediaAssetFailure.OwnerNotFound;
        }

        return ownerType switch
        {
            MediaAssetOwnerType.Vehicle => await AuthorizeVehicleAsync(
                accessContext, ownerEntityId, cancellationToken
            ),
            MediaAssetOwnerType.Booking => await AuthorizeBookingAsync(
                accessContext, ownerEntityId, cancellationToken
            ),
            MediaAssetOwnerType.ProgressUpdate => await AuthorizeProgressUpdateAsync(
                accessContext, ownerEntityId, cancellationToken
            ),
            MediaAssetOwnerType.Feedback => await AuthorizeFeedbackAsync(
                accessContext, ownerEntityId, cancellationToken
            ),
            MediaAssetOwnerType.Invoice => await AuthorizeInvoiceAsync(
                accessContext, ownerEntityId, cancellationToken
            ),
            _ => MediaAssetFailure.InvalidRequest
        };
    }

    // Purpose:
    // Checks whether the supplied media owner record exists in the corresponding application
    // table.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - ownerType: The owner type value required by this operation.
    // - ownerEntityId: The unique identifier of the owner entity record involved in the
    // operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous bool value used by the calling controller, background task, or
    // service.
    //
    // Expected failure cases:
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    private async Task<bool> OwnerExistsAsync(
        MediaAssetOwnerType ownerType,
        Guid ownerEntityId,
        CancellationToken cancellationToken
    )
    {
        return ownerType switch
        {
            MediaAssetOwnerType.Vehicle => await _context.Vehicles.AnyAsync(
                vehicle => vehicle.VehicleId == ownerEntityId, cancellationToken
            ),
            MediaAssetOwnerType.Booking => await _context.ServiceBookings.AnyAsync(
                booking => booking.BookingId == ownerEntityId, cancellationToken
            ),
            MediaAssetOwnerType.ProgressUpdate => await _context.ServiceProgressUpdates.AnyAsync(
                update => update.ServiceProgressUpdateId == ownerEntityId, cancellationToken
            ),
            MediaAssetOwnerType.Feedback => await _context.ServiceFeedbacks.AnyAsync(
                feedback => feedback.ServiceFeedbackId == ownerEntityId, cancellationToken
            ),
            MediaAssetOwnerType.Invoice => await _context.Invoices.AnyAsync(
                invoice => invoice.InvoiceId == ownerEntityId, cancellationToken
            ),
            _ => false
        };
    }

    // Purpose:
    // Checks role and ownership rules for media attached to a vehicle.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - vehicleId: The unique identifier of the vehicle record involved in the operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous MediaAssetFailure value used by the calling controller, background
    // task, or service.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - The current user or role is not permitted to access the owner, record, purpose, or
    // state transition.
    private async Task<MediaAssetFailure> AuthorizeVehicleAsync(
        MediaAssetAccessContext accessContext,
        Guid vehicleId,
        CancellationToken cancellationToken
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var ownerUserId = await _context.Vehicles
            .AsNoTracking()
            .Where(vehicle => vehicle.VehicleId == vehicleId)
            .Select(vehicle => vehicle.OwnerUserId)
            .FirstOrDefaultAsync(cancellationToken);

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (ownerUserId is null)
        {
            return MediaAssetFailure.OwnerNotFound;
        }

        return accessContext.IsCustomer && ownerUserId == accessContext.UserId
            ? MediaAssetFailure.None
            : MediaAssetFailure.AccessDenied;
    }

    // Purpose:
    // Checks role, ownership, assignment, and administrative rules for media attached to a
    // booking.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous MediaAssetFailure value used by the calling controller, background
    // task, or service.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - The current user or role is not permitted to access the owner, record, purpose, or
    // state transition.
    private async Task<MediaAssetFailure> AuthorizeBookingAsync(
        MediaAssetAccessContext accessContext,
        Guid bookingId,
        CancellationToken cancellationToken
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var bookingAccess = await _context.ServiceBookings
            .AsNoTracking()
            .Where(booking => booking.BookingId == bookingId)
            .Select(booking => new
            {
                booking.CustomerUserId,
                MechanicUserId = booking.Assignment == null
                    ? null
                    : booking.Assignment.MechanicUserId
            })
            .FirstOrDefaultAsync(cancellationToken);

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (bookingAccess is null)
        {
            return MediaAssetFailure.OwnerNotFound;
        }

        // Step: Enforce ownership, role, or assignment boundaries before exposing or changing
        // protected data.
        if (accessContext.IsCustomer && bookingAccess.CustomerUserId == accessContext.UserId)
        {
            return MediaAssetFailure.None;
        }

        return accessContext.IsMechanic && bookingAccess.MechanicUserId == accessContext.UserId
            ? MediaAssetFailure.None
            : MediaAssetFailure.AccessDenied;
    }

    // Purpose:
    // Checks access to media attached to a mechanic progress update through its parent
    // booking.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - progressUpdateId: The unique identifier of the progress update record involved in the
    // operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous MediaAssetFailure value used by the calling controller, background
    // task, or service.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - The current user or role is not permitted to access the owner, record, purpose, or
    // state transition.
    private async Task<MediaAssetFailure> AuthorizeProgressUpdateAsync(
        MediaAssetAccessContext accessContext,
        Guid progressUpdateId,
        CancellationToken cancellationToken
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var progressAccess = await _context.ServiceProgressUpdates
            .AsNoTracking()
            .Where(update => update.ServiceProgressUpdateId == progressUpdateId)
            .Select(update => new
            {
                update.MechanicUserId,
                CustomerUserId = update.Booking.CustomerUserId
            })
            .FirstOrDefaultAsync(cancellationToken);

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (progressAccess is null)
        {
            return MediaAssetFailure.OwnerNotFound;
        }

        // Step: Enforce ownership, role, or assignment boundaries before exposing or changing
        // protected data.
        if (accessContext.IsMechanic && progressAccess.MechanicUserId == accessContext.UserId)
        {
            return MediaAssetFailure.None;
        }

        return accessContext.IsCustomer && progressAccess.CustomerUserId == accessContext.UserId
            ? MediaAssetFailure.None
            : MediaAssetFailure.AccessDenied;
    }

    // Purpose:
    // Checks access to media attached to customer feedback through the related booking.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - feedbackId: The unique identifier of the feedback record involved in the operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous MediaAssetFailure value used by the calling controller, background
    // task, or service.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - The current user or role is not permitted to access the owner, record, purpose, or
    // state transition.
    private async Task<MediaAssetFailure> AuthorizeFeedbackAsync(
        MediaAssetAccessContext accessContext,
        Guid feedbackId,
        CancellationToken cancellationToken
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var customerUserId = await _context.ServiceFeedbacks
            .AsNoTracking()
            .Where(feedback => feedback.ServiceFeedbackId == feedbackId)
            .Select(feedback => feedback.CustomerUserId)
            .FirstOrDefaultAsync(cancellationToken);

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (customerUserId is null)
        {
            return MediaAssetFailure.OwnerNotFound;
        }

        return accessContext.IsCustomer && customerUserId == accessContext.UserId
            ? MediaAssetFailure.None
            : MediaAssetFailure.AccessDenied;
    }

    // Purpose:
    // Checks access to media attached to an invoice through the related customer booking.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - invoiceId: The unique identifier of the invoice record involved in the operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous MediaAssetFailure value used by the calling controller, background
    // task, or service.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - The current user or role is not permitted to access the owner, record, purpose, or
    // state transition.
    private async Task<MediaAssetFailure> AuthorizeInvoiceAsync(
        MediaAssetAccessContext accessContext,
        Guid invoiceId,
        CancellationToken cancellationToken
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var customerUserId = await _context.Invoices
            .AsNoTracking()
            .Where(invoice => invoice.InvoiceId == invoiceId)
            .Select(invoice => invoice.Booking.CustomerUserId)
            .FirstOrDefaultAsync(cancellationToken);

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (customerUserId is null)
        {
            return MediaAssetFailure.OwnerNotFound;
        }

        return accessContext.IsCustomer && customerUserId == accessContext.UserId
            ? MediaAssetFailure.None
            : MediaAssetFailure.AccessDenied;
    }

    // Purpose:
    // Validates owner, purpose, file name, content type, size, and extension before creating
    // a media upload request.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A MediaAssetFailure used by the calling workflow.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    private MediaAssetFailure ValidateCreateRequest(CreateMediaUploadRequest request)
    {
        // Step: Enforce ownership, role, or assignment boundaries before exposing or changing
        // protected data.
        if (!Enum.IsDefined(request.OwnerType) ||
            !Enum.IsDefined(request.Purpose) ||
            request.OwnerEntityId == Guid.Empty ||
            request.FileSizeBytes <= 0 ||
            request.FileSizeBytes > _options.MaxUploadBytes)
        {
            return MediaAssetFailure.InvalidRequest;
        }

        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var fileName = NormalizeFileName(request.OriginalFileName);
        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var contentType = NormalizeContentType(request.ContentType);
        // Step: Enforce ownership, role, or assignment boundaries before exposing or changing
        // protected data.
        if (fileName.Length is 0 or > 255 ||
            contentType.Length is 0 or > 100 ||
            !_options.AllowedContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase) ||
            !ContentTypeExtensions.ContainsKey(contentType) ||
            !HasExpectedFileExtension(fileName, contentType) ||
            !IsPurposeAllowedForOwner(request.OwnerType, request.Purpose))
        {
            return MediaAssetFailure.InvalidRequest;
        }

        return MediaAssetFailure.None;
    }

    // Purpose:
    // Applies purpose-specific upload authorization after general owner access has succeeded.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - ownerType: The owner type value required by this operation.
    // - ownerEntityId: The unique identifier of the owner entity record involved in the
    // operation.
    // - purpose: The purpose value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous MediaAssetFailure value used by the calling controller, background
    // task, or service.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - The current user or role is not permitted to access the owner, record, purpose, or
    // state transition.
    private async Task<MediaAssetFailure> AuthorizeCreatePurposeAsync(
        MediaAssetAccessContext accessContext,
        MediaAssetOwnerType ownerType,
        Guid ownerEntityId,
        MediaAssetPurpose purpose,
        CancellationToken cancellationToken
    )
    {
        // Owner authorization is evaluated before this method. This second,
        // purpose-aware rule prevents a customer from uploading mechanic-only
        // repair or completion evidence to a booking that they own.
        if (accessContext.IsAdmin)
        {
            return MediaAssetFailure.None;
        }

        return ownerType switch
        {
            MediaAssetOwnerType.Vehicle =>
                accessContext.IsCustomer &&
                purpose is MediaAssetPurpose.VehicleDocument or MediaAssetPurpose.Other
                    ? MediaAssetFailure.None
                    : MediaAssetFailure.AccessDenied,

            MediaAssetOwnerType.Booking => await AuthorizeBookingPurposeAsync(
                accessContext,
                ownerEntityId,
                purpose,
                cancellationToken
            ),

            MediaAssetOwnerType.ProgressUpdate => await AuthorizeProgressUpdatePurposeAsync(
                accessContext,
                ownerEntityId,
                purpose,
                cancellationToken
            ),

            MediaAssetOwnerType.Feedback =>
                accessContext.IsCustomer &&
                purpose is MediaAssetPurpose.BookingAttachment or MediaAssetPurpose.Other
                    ? MediaAssetFailure.None
                    : MediaAssetFailure.AccessDenied,

            // Invoice media is reserved for an administrative override until a
            // dedicated payment-proof workflow is implemented.
            MediaAssetOwnerType.Invoice => MediaAssetFailure.AccessDenied,
            _ => MediaAssetFailure.InvalidRequest
        };
    }

    // Purpose:
    // Enforces which roles may upload each booking-media purpose at the booking’s current
    // workflow state.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - purpose: The purpose value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous MediaAssetFailure value used by the calling controller, background
    // task, or service.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - The current user or role is not permitted to access the owner, record, purpose, or
    // state transition.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    private async Task<MediaAssetFailure> AuthorizeBookingPurposeAsync(
        MediaAssetAccessContext accessContext,
        Guid bookingId,
        MediaAssetPurpose purpose,
        CancellationToken cancellationToken
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var bookingAccess = await _context.ServiceBookings
            .AsNoTracking()
            .Where(booking => booking.BookingId == bookingId)
            .Select(booking => new
            {
                booking.CustomerUserId,
                booking.Status,
                MechanicUserId = booking.Assignment == null
                    ? null
                    : booking.Assignment.MechanicUserId
            })
            .FirstOrDefaultAsync(cancellationToken);

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (bookingAccess is null)
        {
            return MediaAssetFailure.OwnerNotFound;
        }

        // Step: Enforce ownership, role, or assignment boundaries before exposing or changing
        // protected data.
        if (accessContext.IsCustomer &&
            bookingAccess.CustomerUserId == accessContext.UserId)
        {
            return purpose is MediaAssetPurpose.BookingAttachment or MediaAssetPurpose.Other &&
                   bookingAccess.Status is not BookingStatus.Completed and
                       not BookingStatus.Cancelled and
                       not BookingStatus.Rejected
                ? MediaAssetFailure.None
                : MediaAssetFailure.AccessDenied;
        }

        // Step: Enforce ownership, role, or assignment boundaries before exposing or changing
        // protected data.
        if (accessContext.IsMechanic &&
            bookingAccess.MechanicUserId == accessContext.UserId)
        {
            // Step: Enforce the allowed workflow state before applying the requested
            // transition.
            if (purpose == MediaAssetPurpose.RepairPhoto &&
                bookingAccess.Status is BookingStatus.Assigned or BookingStatus.InProgress)
            {
                return MediaAssetFailure.None;
            }

            // Completion evidence must be submitted before the mechanic closes
            // the booking, while the work remains in progress.
            if (purpose == MediaAssetPurpose.CompletionEvidence &&
                bookingAccess.Status == BookingStatus.InProgress)
            {
                return MediaAssetFailure.None;
            }
        }

        return MediaAssetFailure.AccessDenied;
    }

    // Purpose:
    // Enforces which media purposes are allowed for mechanic progress-update owners.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - accessContext: The access context value required by this operation.
    // - progressUpdateId: The unique identifier of the progress update record involved in the
    // operation.
    // - purpose: The purpose value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous MediaAssetFailure value used by the calling controller, background
    // task, or service.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - The current user or role is not permitted to access the owner, record, purpose, or
    // state transition.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    private async Task<MediaAssetFailure> AuthorizeProgressUpdatePurposeAsync(
        MediaAssetAccessContext accessContext,
        Guid progressUpdateId,
        MediaAssetPurpose purpose,
        CancellationToken cancellationToken
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var progressAccess = await _context.ServiceProgressUpdates
            .AsNoTracking()
            .Where(update => update.ServiceProgressUpdateId == progressUpdateId)
            .Select(update => new
            {
                update.MechanicUserId,
                update.Status
            })
            .FirstOrDefaultAsync(cancellationToken);

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (progressAccess is null)
        {
            return MediaAssetFailure.OwnerNotFound;
        }

        // Step: Enforce ownership, role, or assignment boundaries before exposing or changing
        // protected data.
        if (!accessContext.IsMechanic ||
            progressAccess.MechanicUserId != accessContext.UserId)
        {
            return MediaAssetFailure.AccessDenied;
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (purpose is MediaAssetPurpose.ProgressEvidence or MediaAssetPurpose.RepairPhoto &&
            progressAccess.Status is BookingStatus.Assigned or BookingStatus.InProgress or BookingStatus.Completed)
        {
            return MediaAssetFailure.None;
        }

        return purpose == MediaAssetPurpose.CompletionEvidence &&
               progressAccess.Status == BookingStatus.Completed
            ? MediaAssetFailure.None
            : MediaAssetFailure.AccessDenied;
    }

    // Purpose:
    // Checks whether a media purpose is compatible with the selected owner type.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - ownerType: The owner type value required by this operation.
    // - purpose: The purpose value required by this operation.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A bool used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static bool IsPurposeAllowedForOwner(MediaAssetOwnerType ownerType, MediaAssetPurpose purpose)
    {
        return ownerType switch
        {
            MediaAssetOwnerType.Vehicle => purpose is MediaAssetPurpose.VehicleDocument or MediaAssetPurpose.Other,
            MediaAssetOwnerType.Booking => purpose is MediaAssetPurpose.BookingAttachment or MediaAssetPurpose.RepairPhoto or MediaAssetPurpose.CompletionEvidence or MediaAssetPurpose.Other,
            MediaAssetOwnerType.ProgressUpdate => purpose is MediaAssetPurpose.ProgressEvidence or MediaAssetPurpose.RepairPhoto or MediaAssetPurpose.CompletionEvidence,
            MediaAssetOwnerType.Feedback => purpose is MediaAssetPurpose.BookingAttachment or MediaAssetPurpose.Other,
            MediaAssetOwnerType.Invoice => purpose is MediaAssetPurpose.Other,
            _ => false
        };
    }

    // Purpose:
    // Builds a collision-resistant object-storage key using owner, purpose, date, and
    // generated identifiers.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - ownerType: The owner type value required by this operation.
    // - ownerEntityId: The unique identifier of the owner entity record involved in the
    // operation.
    // - mediaAssetId: The unique identifier of the media asset record involved in the
    // operation.
    // - contentType: The content type value required by this operation.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private string BuildObjectKey(
        MediaAssetOwnerType ownerType,
        Guid ownerEntityId,
        Guid mediaAssetId,
        string contentType
    )
    {
        var prefix = _options.ObjectKeyPrefix.Trim('/');
        var extension = ContentTypeExtensions[contentType];
        return string.Join(
            '/',
            prefix,
            ownerType.ToString().ToLowerInvariant(),
            ownerEntityId.ToString("N"),
            mediaAssetId.ToString("N") + extension
        );
    }

    // Purpose:
    // Reports whether object storage is configured and available for media operations.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - None; required context comes from injected dependencies or the current service state.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by the caller without
    // changing unrelated application state.
    //
    // Returns:
    // - A bool used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private bool IsStorageAvailable() => _options.Enabled && _options.HasValidConfiguration();

    // Purpose:
    // Marks a pending media asset as failed after upload verification or storage processing
    // cannot complete.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - mediaAsset: The media asset value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    //
    // Returns:
    // - Completion when the operation has finished; state changes are visible through the
    // shared unit of work or external integration.
    //
    // Expected failure cases:
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    private async Task MarkAsFailedAsync(MediaAsset mediaAsset, CancellationToken cancellationToken)
    {
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        mediaAsset.Status = MediaAssetStatus.Failed;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        mediaAsset.UpdatedAt = DateTimeOffset.UtcNow;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);
    }

    // Purpose:
    // Attempts to remove an invalid uploaded object and then records the media asset as
    // failed.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - mediaAsset: The media asset value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by the caller without
    // changing unrelated application state.
    //
    // Returns:
    // - Completion when the operation has finished; state changes are visible through the
    // shared unit of work or external integration.
    //
    // Expected failure cases:
    // - Object-storage configuration, connectivity, metadata, or missing-object failures are
    // converted into media failure codes where handled.
    private async Task DeleteInvalidObjectAndMarkFailedAsync(MediaAsset mediaAsset, CancellationToken cancellationToken)
    {
        try
        {
            var s3Client = _s3ClientFactory.CreateClient();
            await s3Client.DeleteObjectAsync(
                new DeleteObjectRequest
                {
                    BucketName = _options.BucketName,
                    Key = mediaAsset.ObjectKey
                },
                cancellationToken
            );
        }
        catch (Exception exception) when (IsStorageException(exception))
        {
            _logger.LogWarning(
                exception,
                "Rejected media object could not be deleted. MediaAssetId: {MediaAssetId}",
                mediaAsset.MediaAssetId
            );
        }

        await MarkAsFailedAsync(mediaAsset, cancellationToken);
    }

    // Purpose:
    // Writes a structured storage failure log without exposing unsafe object or user data.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - exception: The caught exception being classified or logged.
    // - operation: The operation value required by this operation.
    // - mediaAssetId: The unique identifier of the media asset record involved in the
    // operation.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by the caller without
    // changing unrelated application state.
    //
    // Returns:
    // - Completion when the operation has finished; state changes are visible through the
    // shared unit of work or external integration.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private void LogStorageFailure(Exception exception, string operation, Guid mediaAssetId)
    {
        _logger.LogError(
            exception,
            "S3 media storage operation failed. Operation: {Operation}; MediaAssetId: {MediaAssetId}",
            operation,
            mediaAssetId
        );
    }

    // Purpose:
    // Determines whether an exception originated from the configured object-storage
    // integration.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - exception: The caught exception being classified or logged.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by the caller without
    // changing unrelated application state.
    //
    // Returns:
    // - A bool used by the calling workflow.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    private static bool IsStorageException(Exception exception) =>
        exception is AmazonServiceException or
        AmazonClientException or
        InvalidOperationException;

    // Purpose:
    // Determines whether a storage exception represents a missing object.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - exception: The caught exception being classified or logged.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by the caller without
    // changing unrelated application state.
    //
    // Returns:
    // - A bool used by the calling workflow.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    private static bool IsObjectNotFound(AmazonS3Exception exception) =>
        exception.StatusCode == HttpStatusCode.NotFound ||
        string.Equals(exception.ErrorCode, "NoSuchKey", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(exception.ErrorCode, "NotFound", StringComparison.OrdinalIgnoreCase);

    // Purpose:
    // Determines whether a media record has been soft-deleted.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - mediaAsset: The media asset value required by this operation.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by the caller without
    // changing unrelated application state.
    //
    // Returns:
    // - A bool used by the calling workflow.
    //
    // Expected failure cases:
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    private static bool IsDeleted(MediaAsset mediaAsset) =>
        mediaAsset.Status == MediaAssetStatus.Deleted || mediaAsset.DeletedAt is not null;

    // Purpose:
    // Trims and lowercases a MIME content type before validation and storage.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - contentType: The content type value required by this operation.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string used by the calling workflow.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    private static string NormalizeContentType(string? contentType)
    {
        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(contentType))
        {
            return string.Empty;
        }

        var separatorIndex = contentType.IndexOf(';');
        var normalized = separatorIndex >= 0 ? contentType[..separatorIndex] : contentType;
        return normalized.Trim().ToLowerInvariant();
    }

    // Purpose:
    // Removes unsafe path information and normalizes the client file name used in metadata
    // and downloads.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - originalFileName: The original file name value required by this operation.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string used by the calling workflow.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    private static string NormalizeFileName(string? originalFileName)
    {
        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(originalFileName))
        {
            return string.Empty;
        }

        var normalized = originalFileName.Trim().Replace('\\', '/');
        var lastSlashIndex = normalized.LastIndexOf('/');
        if (lastSlashIndex >= 0)
        {
            normalized = normalized[(lastSlashIndex + 1)..];
        }

        return new string(normalized.Where(character => !char.IsControl(character)).ToArray()).Trim();
    }

    // Purpose:
    // Checks that the normalized file extension is compatible with the submitted MIME content
    // type.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - fileName: The file name value required by this operation.
    // - contentType: The content type value required by this operation.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A bool used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static bool HasExpectedFileExtension(string fileName, string contentType)
    {
        var extension = Path.GetExtension(fileName);
        return contentType switch
        {
            "image/jpeg" => extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
                            extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase),
            "image/png" => extension.Equals(".png", StringComparison.OrdinalIgnoreCase),
            "image/webp" => extension.Equals(".webp", StringComparison.OrdinalIgnoreCase),
            "application/pdf" => extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }

    // Purpose:
    // Escapes characters that could break the HTTP Content-Disposition file-name value.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - fileName: The file name value required by this operation.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by the caller without
    // changing unrelated application state.
    //
    // Returns:
    // - A string used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static string EscapeContentDispositionFileName(string fileName) =>
        fileName.Replace("\\", string.Empty).Replace("\"", string.Empty);

    // Purpose:
    // Maps a media asset entity into the response contract exposed to callers.
    //
    // Called by:
    // Other methods inside MediaAssetService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - mediaAsset: The media asset value required by this operation.
    //
    // Process:
    // 1. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    //
    // Returns:
    // - A MediaAssetResponse used by the calling workflow.
    //
    // Expected failure cases:
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    private static MediaAssetResponse ToResponse(MediaAsset mediaAsset) => new()
    {
        MediaAssetId = mediaAsset.MediaAssetId,
        OwnerType = mediaAsset.OwnerType,
        OwnerEntityId = mediaAsset.OwnerEntityId,
        Purpose = mediaAsset.Purpose,
        Status = mediaAsset.Status,
        OriginalFileName = mediaAsset.OriginalFileName,
        ContentType = mediaAsset.ContentType,
        FileSizeBytes = mediaAsset.FileSizeBytes,
        UploadedAt = mediaAsset.UploadedAt,
        CreatedAt = mediaAsset.CreatedAt,
        UpdatedAt = mediaAsset.UpdatedAt
    };

    // Type overview:
    // Provides stable named values used to communicate application state or business
    // failures.
    // Callers use these values to translate expected outcomes into controlled user or API responses.
    private enum MediaOwnerAction
    {
        // Represents the expected failure condition: create.
        Create = 1,
        // Represents the expected failure condition: verify.
        Verify = 2,
        // Represents the expected failure condition: read.
        Read = 3,
        // Represents the expected failure condition: delete.
        Delete = 4
    }
}
