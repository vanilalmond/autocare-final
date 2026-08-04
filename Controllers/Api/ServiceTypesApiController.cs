using AutoCare.Caching;
using AutoCare.Common.Responses;
using AutoCare.Configuration;
using AutoCare.Data;
using AutoCare.DTOs.ServiceTypes;
using AutoCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles service types HTTP requests under /api/service-types. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Endpoint-specific attributes determine whether authentication is required.
[ApiController]
[Route("api/service-types")]
public class ServiceTypesApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ICacheService _cacheService;
    private readonly IOptions<CachingOptions> _cachingOptions;

    // Purpose:
    // Initializes ServiceTypesApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates ServiceTypesApiController.
    //
    // Inputs:
    // - context: The Entity Framework database context used for AutoCare persistence and queries.
    // - cacheService: The injected application abstraction responsible for its related workflow or external integration.
    // - cachingOptions: The strongly typed configuration settings supplied through ASP.NET Core options.
    //
    // Process:
    // 1. Stores the dependencies supplied by ASP.NET Core dependency injection so later request handlers can reuse them.
    // 2. Uses the application cache to reduce repeated database work while preserving request cancellation.
    //
    // Returns:
    // - A fully initialized controller instance ready to process requests.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    public ServiceTypesApiController(
        ApplicationDbContext context,
        ICacheService cacheService,
        IOptions<CachingOptions> cachingOptions
    )
    {
        // Step: Retain the context dependency so later controller operations can use it through dependency injection.
        _context = context;
        // Step: Read from or update the cache to avoid unnecessary repeated work.
        _cacheService = cacheService;
        // Step: Retain the caching options dependency so later controller operations can use it through dependency injection.
        _cachingOptions = cachingOptions;
    }

    // Purpose:
    // Retrieves active service types that are currently available for use in customer or booking workflows.
    //
    // Called by:
    // The GET /api/service-types endpoint. Authorization is determined by the controller and endpoint attributes.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<ServiceTypeResponse>>>>
        GetActiveServiceTypes()
    {
        var cached = await GetActiveServiceTypesCachedAsync(
            HttpContext.RequestAborted
        );

        // Step: Expose response metadata that helps the client understand cache or request-processing behaviour.
        Response.Headers["X-AutoCare-Cache"] = cached.Status.ToString();

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<List<ServiceTypeResponse>>.SuccessResponse(
                cached.Value,
                "Active service types retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Retrieves active service type that are currently available for use in customer or booking workflows.
    //
    // Called by:
    // The GET /api/service-types/{serviceTypeId:guid} endpoint. Authorization is determined by the controller and endpoint attributes.
    //
    // Inputs:
    // - serviceTypeId: The unique identifier used to locate or scope the relevant service type record.
    //
    // Process:
    // 1. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - HTTP 404 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership scope.
    [AllowAnonymous]
    [HttpGet("{serviceTypeId:guid}")]
    public async Task<ActionResult<ApiResponse<ServiceTypeResponse>>>
        GetActiveServiceType(Guid serviceTypeId)
    {
        var cached = await GetActiveServiceTypesCachedAsync(
            HttpContext.RequestAborted
        );

        // Step: Expose response metadata that helps the client understand cache or request-processing behaviour.
        Response.Headers["X-AutoCare-Cache"] = cached.Status.ToString();

        var serviceType = cached.Value.FirstOrDefault(item =>
            item.ServiceTypeId == serviceTypeId
        );

        // Step: Stop when the required record or value could not be found.
        if (serviceType is null)
        {
            return NotFound(new ApiErrorResponse
            {
                Code = "SERVICE_TYPE_NOT_FOUND",
                Message = "Service type not found.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<ServiceTypeResponse>.SuccessResponse(
                serviceType,
                "Service type retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Loads active service types through the cache and returns both the data and cache-status metadata.
    //
    // Called by:
    // Other methods in ServiceTypesApiController; this helper is not exposed as a separate HTTP endpoint.
    //
    // Inputs:
    // - cancellationToken: Allows database or service work to stop when the HTTP request is cancelled.
    //
    // Process:
    // 1. Uses the application cache to reduce repeated database work while preserving request cancellation.
    // 2. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    // 3. Maps internal entities or service results into DTOs defined by the public API contract.
    //
    // Returns:
    // - A Task<CacheReadResult<List<ServiceTypeResponse>>> used by the calling controller method.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    private Task<CacheReadResult<List<ServiceTypeResponse>>>
        GetActiveServiceTypesCachedAsync(
            CancellationToken cancellationToken
        )
    {
        // Step: Read from or update the cache to avoid unnecessary repeated work.
        return _cacheService.GetOrCreateAsync(
            AutoCareCacheKeys.ActiveServiceTypes,
            TimeSpan.FromSeconds(
                _cachingOptions.Value.ServiceCatalogueExpirySeconds
            ),
            async token => await _context.ServiceTypes
                .AsNoTracking()
                .Where(serviceType => serviceType.IsActive)
                .OrderBy(serviceType => serviceType.Category)
                .ThenBy(serviceType => serviceType.Name)
                .Select(serviceType => new ServiceTypeResponse
                {
                    ServiceTypeId = serviceType.ServiceTypeId,
                    ServiceCode = serviceType.ServiceCode,
                    Name = serviceType.Name,
                    Description = serviceType.Description,
                    Category = serviceType.Category,
                    EstimatedDurationMinutes =
                        serviceType.EstimatedDurationMinutes,
                    BasePrice = serviceType.BasePrice,
                    IsActive = serviceType.IsActive,
                    CreatedAt = serviceType.CreatedAt
                })
                .ToListAsync(token),
            cancellationToken
        );
    }
}
