using AutoCare.Models.Enums;

namespace AutoCare.DTOs.MediaAssets;

// Purpose:
// Defines the API request contract used when requesting a temporary upload URL for a media file.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
//
// The class is sealed because the API contract is not intended to be extended
// through inheritance.
public sealed class CreateMediaUploadRequest
{
    // Domain entity type that owns and controls access to the media asset.
    public MediaAssetOwnerType OwnerType { get; init; }

    // Identifier of the booking, feedback, or other domain record that owns the media asset.
    public Guid OwnerEntityId { get; init; }

    // Business purpose that determines how the media asset may be used.
    public MediaAssetPurpose Purpose { get; init; }

    // File name supplied by the client before the object is stored.
    public string OriginalFileName { get; init; } = string.Empty;

    // MIME type of the uploaded or downloadable file.
    public string ContentType { get; init; } = string.Empty;

    // Declared or stored file size measured in bytes.
    public long FileSizeBytes { get; init; }
}
