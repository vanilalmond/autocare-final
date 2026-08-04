using AutoCare.Configuration;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoCare.Caching;

// Type overview:
// Resilient distributed-cache adapter that reads and writes JSON values while falling back to the source of truth when cache operations fail.
public sealed class DistributedCacheService : ICacheService
{
    private static readonly ActivitySource ActivitySource =
        new("AutoCare.Caching");

    private static readonly JsonSerializerOptions JsonOptions = new(
        JsonSerializerDefaults.Web
    )
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IDistributedCache _cache;
    private readonly IOptions<CachingOptions> _options;
    private readonly ILogger<DistributedCacheService> _logger;

    // Purpose:
    // Initializes DistributedCacheService and stores the distributed-cache provider, cache configuration, and structured logger.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready DistributedCacheService instance created by dependency injection.
    public DistributedCacheService(
        IDistributedCache cache,
        IOptions<CachingOptions> options,
        ILogger<DistributedCacheService> logger
    )
    {
        _cache = cache;
        _options = options;
        _logger = logger;
    }

    // Purpose:
    // Implements the cache-aside pattern for a typed value.
    //
    // Process:
    // Validates inputs, bypasses disabled caching, attempts JSON deserialization on a cache hit, removes corrupt entries, falls back safely when the cache is unavailable, calls the source factory on a miss, and best-effort writes the result with an absolute expiration.
    //
    // Returns:
    // Returns the value together with Hit, Miss, or Bypassed status; cancellation is always propagated.
    public async Task<CacheReadResult<T>> GetOrCreateAsync<T>(
        string key,
        TimeSpan absoluteExpirationRelativeToNow,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Validate required caller input before interacting with cache, database, or external services.
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(factory);

        // Step: Respect the feature toggle so this optional infrastructure component can be disabled safely.
        if (!_options.Value.Enabled)
        {
            _logger.LogDebug(
                "Cache bypassed because caching is disabled. CacheKey: {CacheKey}",
                key
            );

            // Step: Return both the resolved value and cache outcome so callers and telemetry can distinguish the execution path.
            return new CacheReadResult<T>(
                await factory(cancellationToken),
                CacheReadStatus.Bypassed
            );
        }

        // Step: Create a trace span so this operation can be correlated across application and cloud telemetry.
        using var activity = ActivitySource.StartActivity(
            "cache.get-or-create"
        );
        activity?.SetTag("cache.key", key);
        activity?.SetTag("cache.provider", _options.Value.Provider);

        try
        {
            // Step: Call the distributed-cache provider while keeping provider failure separate from the source-of-truth operation.
            var serialized = await _cache.GetStringAsync(
                key,
                cancellationToken
            );

            if (!string.IsNullOrWhiteSpace(serialized))
            {
                try
                {
                    var cachedValue = JsonSerializer.Deserialize<T>(
                        serialized,
                        JsonOptions
                    );

                    if (cachedValue is not null)
                    {
                        activity?.SetTag("cache.status", "hit");
                        _logger.LogInformation(
                            "Cache hit. CacheKey: {CacheKey}",
                            key
                        );

                        // Step: Return both the resolved value and cache outcome so callers and telemetry can distinguish the execution path.
                        return new CacheReadResult<T>(
                            cachedValue,
                            CacheReadStatus.Hit
                        );
                    }
                }
                catch (JsonException exception)
                {
                    _logger.LogWarning(
                        exception,
                        "Invalid cached JSON was removed. CacheKey: {CacheKey}",
                        key
                    );

                    await _cache.RemoveAsync(key, cancellationToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Cache read failed; continuing with the source of truth. CacheKey: {CacheKey}",
                key
            );

            activity?.SetTag("cache.status", "unavailable");

            // Step: Return both the resolved value and cache outcome so callers and telemetry can distinguish the execution path.
            return new CacheReadResult<T>(
                await factory(cancellationToken),
                CacheReadStatus.Bypassed
            );
        }

        // Step: Await the dependent operation before deciding the next workflow state.
        var value = await factory(cancellationToken);

        try
        {
            var serialized = JsonSerializer.Serialize(value, JsonOptions);

            await _cache.SetStringAsync(
                key,
                serialized,
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow =
                        absoluteExpirationRelativeToNow
                },
                cancellationToken
            );
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Cache write failed; the request still completed from the source of truth. CacheKey: {CacheKey}",
                key
            );
        }

        activity?.SetTag("cache.status", "miss");
        _logger.LogInformation(
            "Cache miss. CacheKey: {CacheKey}",
            key
        );

        // Step: Return both the resolved value and cache outcome so callers and telemetry can distinguish the execution path.
        return new CacheReadResult<T>(value, CacheReadStatus.Miss);
    }

    // Purpose:
    // Invalidates one distributed-cache key without making the calling business operation fail when the cache is unavailable.
    //
    // Process:
    // Validates the key, skips work when caching is disabled, removes the entry, logs the result, and propagates cancellation while treating provider errors as non-fatal.
    //
    // Returns:
    // Completes after best-effort invalidation.
    public async Task RemoveAsync(
        string key,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Validate required caller input before interacting with cache, database, or external services.
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (!_options.Value.Enabled)
        {
            return;
        }

        try
        {
            await _cache.RemoveAsync(key, cancellationToken);
            _logger.LogInformation(
                "Cache entry invalidated. CacheKey: {CacheKey}",
                key
            );
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Cache invalidation failed. CacheKey: {CacheKey}",
                key
            );
        }
    }
}
