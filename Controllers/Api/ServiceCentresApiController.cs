using AutoCare.Caching;
using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.Configuration;
using AutoCare.Data;
using AutoCare.DTOs.ServiceCentres;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AutoCare.Controllers.Api;

// Controller overview:
// Handles service centres HTTP requests under /api/service-centres. The controller is responsible
// for HTTP concerns such as model binding, authorization, status codes, DTO
// mapping, trace identifiers, and cancellation. Business rules remain in the
// relevant services or database-query helpers. Access is restricted by the controller authorization policy (AppRoles.Customer).
[ApiController]
[Route("api/service-centres")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Customer
)]
public class ServiceCentresApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ICacheService _cacheService;
    private readonly IOptions<CachingOptions> _cachingOptions;

    // Purpose:
    // Initializes ServiceCentresApiController and retains the dependencies required by its request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates ServiceCentresApiController.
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
    public ServiceCentresApiController(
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
    // Retrieves active service centres that are currently available for use in customer or booking workflows.
    //
    // Called by:
    // The GET /api/service-centres endpoint. The controller requires an authenticated JWT with role AppRoles.Customer.
    //
    // Inputs:
    // - None; required context is obtained from the current HTTP request or injected dependencies.
    //
    // Process:
    // 1. Uses the application cache to reduce repeated database work while preserving request cancellation.
    // 2. Loads the required records and related data through Entity Framework using the appropriate ownership and status filters.
    // 3. Maps internal entities or service results into DTOs defined by the public API contract.
    // 4. Wraps the outcome in AutoCare’s standard API response structure and includes the request trace identifier.
    //
    // Returns:
    // - HTTP 200 when that outcome applies.
    // - Successful API responses include a trace identifier for log correlation and support diagnostics.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected failures continue to the application’s global error-handling pipeline.
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<ServiceCentreResponse>>>>
        GetActiveServiceCentres()
    {
        // Step: Read from or update the cache to avoid unnecessary repeated work.
        var cached = await _cacheService.GetOrCreateAsync(
            AutoCareCacheKeys.ActiveServiceCentres,
            TimeSpan.FromSeconds(
                _cachingOptions.Value.ServiceCentreExpirySeconds
            ),
            async token => await _context.ServiceCentres
                .AsNoTracking()
                .Where(serviceCentre => serviceCentre.IsActive)
                .OrderBy(serviceCentre => serviceCentre.City)
                .ThenBy(serviceCentre => serviceCentre.Name)
                .Select(serviceCentre => new ServiceCentreResponse
                {
                    ServiceCentreId = serviceCentre.ServiceCentreId,
                    Name = serviceCentre.Name,
                    AddressLine1 = serviceCentre.AddressLine1,
                    AddressLine2 = serviceCentre.AddressLine2,
                    City = serviceCentre.City,
                    State = serviceCentre.State,
                    PostalCode = serviceCentre.PostalCode,
                    Country = serviceCentre.Country,
                    ContactNumber = serviceCentre.ContactNumber,
                    Email = serviceCentre.Email,
                    OpeningTime = serviceCentre.OpeningTime,
                    ClosingTime = serviceCentre.ClosingTime,
                    IsActive = serviceCentre.IsActive,
                    CreatedAt = serviceCentre.CreatedAt,
                    UpdatedAt = serviceCentre.UpdatedAt
                })
                .ToListAsync(token),
            HttpContext.RequestAborted
        );

        // Step: Expose response metadata that helps the client understand cache or request-processing behaviour.
        Response.Headers["X-AutoCare-Cache"] = cached.Status.ToString();

        // Step: Return a successful API response to the caller.
        return Ok(
            ApiResponse<List<ServiceCentreResponse>>.SuccessResponse(
                cached.Value,
                "Active service centres retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }
}
