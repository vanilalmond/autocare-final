namespace AutoCare.Caching;

// Type overview:
// Central catalogue of stable distributed-cache keys so producers and invalidators use identical names.
public static class AutoCareCacheKeys
{
    // Version keys if the cached DTO shape changes in a later release.
    // Stable distributed-cache key for the active service types dataset.
    public const string ActiveServiceTypes =
        "autocare:catalogue:active-service-types:v1";

    // Stable distributed-cache key for the active service centres dataset.
    public const string ActiveServiceCentres =
        "autocare:service-centres:active:v1";
}
