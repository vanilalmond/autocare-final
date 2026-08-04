namespace AutoCare.DTOs.MediaAssets;

// Purpose:
// Defines the public response contract for the result of deleting a stored media asset.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
//
// The class is sealed because the API contract is not intended to be extended
// through inheritance.
public sealed class MediaAssetDeleteResponse
{
    // Unique identifier of the media asset.
    public Guid MediaAssetId { get; init; }

    // Indicates whether the underlying object was removed from external storage.
    public bool DeletedFromStorage { get; init; }

    // UTC timestamp indicating when the media asset deletion completed.
    public DateTimeOffset DeletedAt { get; init; }
}
