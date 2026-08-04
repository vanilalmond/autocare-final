using AutoCare.Models.Enums;

namespace AutoCare.DTOs.MediaAssets;

// Purpose:
// Defines the public response contract for metadata describing a stored media asset.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
//
// The class is sealed because the API contract is not intended to be extended
// through inheritance.
public sealed class MediaAssetResponse
{
    // Unique identifier of the media asset.
    public Guid MediaAssetId { get; init; }

    // Domain entity type that owns and controls access to the media asset.
    public MediaAssetOwnerType OwnerType { get; init; }

    // Identifier of the booking, feedback, or other domain record that owns the media asset.
    public Guid OwnerEntityId { get; init; }

    // Business purpose that determines how the media asset may be used.
    public MediaAssetPurpose Purpose { get; init; }

    // Current lifecycle status of the represented record.
    public MediaAssetStatus Status { get; init; }

    // File name supplied by the client before the object is stored.
    public string OriginalFileName { get; init; } = string.Empty;

    // MIME type of the uploaded or downloadable file.
    public string ContentType { get; init; } = string.Empty;

    // Declared or stored file size measured in bytes.
    public long FileSizeBytes { get; init; }

    // UTC timestamp indicating when storage upload completion was confirmed.
    public DateTimeOffset? UploadedAt { get; init; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; init; }

    // UTC timestamp indicating when the represented record was last modified.
    public DateTimeOffset UpdatedAt { get; init; }
}
