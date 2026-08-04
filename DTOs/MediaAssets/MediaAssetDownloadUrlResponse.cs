namespace AutoCare.DTOs.MediaAssets;

// Purpose:
// Defines the public response contract for a temporary download link for a private media asset.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
//
// The class is sealed because the API contract is not intended to be extended
// through inheritance.
public sealed class MediaAssetDownloadUrlResponse
{
    // Unique identifier of the media asset.
    public Guid MediaAssetId { get; init; }

    // File name presented to the client when downloading the media asset.
    public string FileName { get; init; } = string.Empty;

    // MIME type of the uploaded or downloadable file.
    public string ContentType { get; init; } = string.Empty;

    // Short-lived signed URL used to download the private media file.
    public string DownloadUrl { get; init; } = string.Empty;

    // UTC timestamp after which the token, challenge, or signed URL is no longer valid.
    public DateTimeOffset ExpiresAt { get; init; }
}
