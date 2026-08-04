namespace AutoCare.DTOs.MediaAssets;

// Purpose:
// Defines the public response contract for media upload.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
//
// The class is sealed because the API contract is not intended to be extended
// through inheritance.
public sealed class MediaUploadRequestResponse
{
    // Metadata record created for the file that the client is expected to upload.
    public MediaAssetResponse MediaAsset { get; init; } = null!;

    // Short-lived signed URL to which the client uploads the file directly.
    public string UploadUrl { get; init; } = string.Empty;

    // HTTP method the client must use when sending the file to the upload URL.
    public string HttpMethod { get; init; } = "PUT";

    // UTC timestamp after which the token, challenge, or signed URL is no longer valid.
    public DateTimeOffset ExpiresAt { get; init; }

    // Additional HTTP headers the client must include when uploading the file.
    public IReadOnlyDictionary<string, string> RequiredHeaders { get; init; }
        = new Dictionary<string, string>();
}
