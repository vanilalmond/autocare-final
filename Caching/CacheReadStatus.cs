namespace AutoCare.Caching;

// Type overview:
// Describes whether a cache read was served from cache, populated after a miss, or bypassed because caching was unavailable or disabled.
public enum CacheReadStatus
{
    // Caching was disabled or unavailable, so the value came directly from the source of truth.
    Bypassed = 0,
    // The value was found and successfully deserialized from distributed cache.
    Hit = 1,
    // No usable cached value existed, so the source factory was called and the result was cached best-effort.
    Miss = 2
}
