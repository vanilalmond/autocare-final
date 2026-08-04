using AutoCare.Caching;
using AutoCare.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AutoCare.Infrastructure;

// This invalidates only cache entries whose source entity was changed. It runs
// after EF Core successfully saves data, so stale catalogue/centre cache data
// is not returned after admin write operations.
// Type overview:
// Entity Framework interceptor that detects catalogue changes and invalidates affected distributed-cache entries only after a successful save.
public sealed class CacheInvalidationSaveChangesInterceptor
    : SaveChangesInterceptor
{
    private readonly ICacheService _cacheService;
    private readonly ILogger<CacheInvalidationSaveChangesInterceptor> _logger;

    private bool _invalidateServiceTypes;
    private bool _invalidateServiceCentres;

    // Purpose:
    // Initializes CacheInvalidationSaveChangesInterceptor and stores the cache abstraction and logger used after successful database writes.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready CacheInvalidationSaveChangesInterceptor instance created by dependency injection.
    public CacheInvalidationSaveChangesInterceptor(
        ICacheService cacheService,
        ILogger<CacheInvalidationSaveChangesInterceptor> logger
    )
    {
        _cacheService = cacheService;
        _logger = logger;
    }

    // Purpose:
    // Captures which cache entries will become stale before Entity Framework writes changes.
    //
    // Process:
    // Inspects tracked entity states before persistence and records invalidation requirements without touching the cache yet.
    //
    // Returns:
    // Returns the original interception result so saving continues normally.
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        CaptureInvalidationRequirements(eventData.Context);

        return ValueTask.FromResult(result);
    }

    // Purpose:
    // Invalidates captured cache entries only after the database save succeeds.
    //
    // Process:
    // Performs best-effort asynchronous invalidation, logs operational failures through the cache service, resets per-save state, and preserves the original save result.
    //
    // Returns:
    // Returns the number of saved entries.
    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default
    )
    {
        await InvalidateAsync(cancellationToken);
        return result;
    }

    // Purpose:
    // Clears captured invalidation state when the database save fails.
    //
    // Process:
    // Avoids invalidating cache entries for changes that were never committed.
    //
    // Returns:
    // Returns a completed task.
    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default
    )
    {
        Reset();
        return Task.CompletedTask;
    }

    // Purpose:
    // Examines the change tracker and decides which catalogue cache keys must be removed after commit.
    //
    // Process:
    // Detects relevant added, modified, or deleted entities and stores boolean flags for the current save operation.
    //
    // Returns:
    // Updates interceptor state without performing I/O.
    private void CaptureInvalidationRequirements(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        _invalidateServiceTypes |= context.ChangeTracker
            .Entries<ServiceType>()
            .Any(entry => entry.State is EntityState.Added or
                                     EntityState.Modified or
                                     EntityState.Deleted);

        _invalidateServiceCentres |= context.ChangeTracker
            .Entries<ServiceCentre>()
            .Any(entry => entry.State is EntityState.Added or
                                     EntityState.Modified or
                                     EntityState.Deleted);
    }

    // Purpose:
    // Removes each cache entry marked stale by the pre-save capture step.
    //
    // Process:
    // Calls the cache abstraction for service centres, service types, or other configured catalogue entries as required.
    //
    // Returns:
    // Completes after all required best-effort removals.
    private async Task InvalidateAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (_invalidateServiceTypes)
            {
                await _cacheService.RemoveAsync(
                    AutoCareCacheKeys.ActiveServiceTypes,
                    cancellationToken
                );
            }

            if (_invalidateServiceCentres)
            {
                await _cacheService.RemoveAsync(
                    AutoCareCacheKeys.ActiveServiceCentres,
                    cancellationToken
                );
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            // Cache removal is best-effort: persisted business data remains
            // authoritative even if a transient cache provider is unavailable.
            _logger.LogWarning(
                exception,
                "Cache invalidation after a successful database save failed."
            );
        }
        finally
        {
            Reset();
        }
    }

    // Purpose:
    // Resets per-save invalidation flags so state cannot leak into a later DbContext save.
    //
    // Process:
    // Clears every captured requirement after success or failure.
    //
    // Returns:
    // Returns no value.
    private void Reset()
    {
        _invalidateServiceTypes = false;
        _invalidateServiceCentres = false;
    }
}
