namespace AutoCare.Caching;

// Type overview:
// Application abstraction for cache-aside reads and explicit invalidation, allowing callers to avoid depending on a concrete cache provider.
public interface ICacheService
{
    Task<CacheReadResult<T>> GetOrCreateAsync<T>(
        string key,
        TimeSpan absoluteExpirationRelativeToNow,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken = default
    );

    Task RemoveAsync(
        string key,
        CancellationToken cancellationToken = default
    );
}
