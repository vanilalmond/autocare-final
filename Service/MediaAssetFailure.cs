namespace AutoCare.Services;

// Type overview:
// Lists stable failure codes for secure media operations and object-storage integration.
// Callers use these values to translate expected outcomes into controlled user or API responses.
public enum MediaAssetFailure
{
    // No failure occurred; the operation completed successfully.
    None = 0,
    // The submitted media request is incomplete, malformed, or unsupported.
    InvalidRequest = 1,
    // The required owner record could not be found.
    OwnerNotFound = 2,
    // The authenticated user or role is not authorized for the requested operation.
    AccessDenied = 3,
    // The required media asset record could not be found.
    MediaAssetNotFound = 4,
    // The media record was already soft-deleted before this operation.
    MediaAssetAlreadyDeleted = 5,
    // The media record exists but upload verification has not made it available yet.
    MediaAssetNotReady = 6,
    // Upload verification could not find the expected object in storage.
    UploadedObjectNotFound = 7,
    // The uploaded object does not match the expected size, type, or metadata.
    UploadedObjectMetadataMismatch = 8,
    // The object-storage operation failed after the request had been validated.
    StorageOperationFailed = 9,
    // Object storage is unavailable because required configuration is missing.
    StorageNotConfigured = 10
}
