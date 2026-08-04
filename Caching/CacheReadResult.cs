namespace AutoCare.Caching;

// Type overview:
// Immutable result that returns a cached or source value together with whether the read was a hit, miss, or bypass.
public sealed record CacheReadResult<T>(
    T Value,
    CacheReadStatus Status
);
