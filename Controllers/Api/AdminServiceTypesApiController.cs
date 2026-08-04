using AutoCare.Common.Constants;
using AutoCare.Common.Responses;
using AutoCare.Data;
using AutoCare.DTOs.ServiceTypes;
using AutoCare.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Controllers.Api;

// Controller responsibility:
// Provides administrator-only endpoints for maintaining the service types
// offered by AutoCare. The controller reads and writes the service-type
// catalogue directly through ApplicationDbContext, enforces unique service codes
// and names, and deactivates records instead of deleting them.
//
// Security and design notes:
// - Every endpoint requires a JWT containing the Admin role.
// - Business rules remain in services or explicit workflow code; the controller
//   owns HTTP binding, response mapping, and safe error translation.
[ApiController]
[Route("api/admin/service-types")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = AppRoles.Admin
)]
public class AdminServiceTypesApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    // Purpose:
    // Initializes AdminServiceTypesApiController and stores the dependencies
    // required by its API request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when the controller is instantiated for an
    // incoming request.
    //
    // Inputs:
    // - context (ApplicationDbContext): Entity Framework database context used to
    // query and persist AutoCare data.
    //
    // Process:
    // 1. Stores each injected dependency in a private read-only field so all
    // request handlers use the configured application services or database
    // context.
    // 2. Performs no business operation or database query during construction.
    //
    // Returns:
    // - No return value; ASP.NET Core receives the initialized controller
    // instance.
    public AdminServiceTypesApiController(ApplicationDbContext context)
    {
        // Store `context` in `_context` so later request handlers can reuse the injected dependency.
        _context = context;
    }

    // Purpose:
    // Retrieves service types required by the administration workflow and maps the
    // stored data into API response models.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/admin/service-types
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Process:
    // 1. Queries or updates the `ServiceTypes` data through Entity Framework Core.
    // 2. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<ServiceTypeResponse>>>>
        GetAllServiceTypes()
    {
        // Load the required record and related navigation data from PostgreSQL through Entity Framework Core.
        var serviceTypes = await _context.ServiceTypes
            .AsNoTracking()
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
            .ToListAsync();

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<List<ServiceTypeResponse>>.SuccessResponse(
                serviceTypes,
                "Service types retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Creates a new service type after applying validation, uniqueness, ownership,
    // and persistence rules relevant to the workflow.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/admin/service-types
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - request (CreateServiceTypeRequest): Validated request DTO populated from
    // the submitted JSON request body.
    //
    // Process:
    // 1. Queries or updates the `ServiceTypes` data through Entity Framework Core.
    // 2. Persists the validated entity changes to PostgreSQL only after all
    // preceding checks pass.
    // 3. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 201 with the created resource and a Location route that can retrieve
    // it.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    [HttpPost]
    public async Task<ActionResult<ApiResponse<ServiceTypeResponse>>>
        CreateServiceType([FromBody] CreateServiceTypeRequest request)
    {
        // Normalize the service code so uniqueness checks are case-consistent.
        var serviceCode = request.ServiceCode.Trim().ToUpperInvariant();
        // Trim the submitted display name before comparison and persistence.
        var name = request.Name.Trim();

        // Load the required record and related navigation data from PostgreSQL through Entity Framework Core.
        var codeExists = await _context.ServiceTypes
            .AnyAsync(serviceType =>
                serviceType.ServiceCode == serviceCode
            );

        // Evaluate the next business or validation condition before continuing the workflow.
        if (codeExists)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return Conflict(new ApiErrorResponse
            {
                Code = "DUPLICATE_SERVICE_CODE",
                Message = "A service type with this service code already exists.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Load the required record and related navigation data from PostgreSQL through Entity Framework Core.
        var nameExists = await _context.ServiceTypes
            .AnyAsync(serviceType =>
                serviceType.Name.ToLower() == name.ToLower()
            );

        // Evaluate the next business or validation condition before continuing the workflow.
        if (nameExists)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return Conflict(new ApiErrorResponse
            {
                Code = "DUPLICATE_SERVICE_NAME",
                Message = "A service type with this name already exists.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Build a new `ServiceType` from the validated values required by this workflow.
        var serviceType = new ServiceType
        {
            ServiceCode = serviceCode,
            Name = name,
            Description = NormalizeOptionalValue(request.Description),
            Category = request.Category,
            EstimatedDurationMinutes = request.EstimatedDurationMinutes,
            BasePrice = request.BasePrice,
            IsActive = true
        };

        // Register the newly created entity with Entity Framework so it is inserted during the next save.
        _context.ServiceTypes.Add(serviceType);

        // Persist all validated pending entity changes to PostgreSQL.
        await _context.SaveChangesAsync();

        // Map internal entities into API response DTOs so persistence-only data is not exposed.
        return CreatedAtAction(
            nameof(GetAllServiceTypes),
            new { serviceTypeId = serviceType.ServiceTypeId },
            ApiResponse<ServiceTypeResponse>.SuccessResponse(
                ToResponse(serviceType),
                "Service type created successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Updates the selected service type after validating the submitted values and
    // the record's current state.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - PUT /api/admin/service-types/{serviceTypeId:guid}
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - serviceTypeId (Guid): Unique identifier of the service type being changed.
    // - request (UpdateServiceTypeRequest): Validated request DTO populated from
    // the submitted JSON request body.
    //
    // Process:
    // 1. Queries or updates the `ServiceTypes` data through Entity Framework Core.
    // 2. Persists the validated entity changes to PostgreSQL only after all
    // preceding checks pass.
    // 3. Maps internal entities into dedicated response DTOs before returning data
    // to the API caller.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 404 when the requested record does not exist.
    // - HTTP 409 when uniqueness, concurrency, or competing state changes prevent
    // the operation.
    [HttpPut("{serviceTypeId:guid}")]
    public async Task<ActionResult<ApiResponse<ServiceTypeResponse>>>
        UpdateServiceType(
            Guid serviceTypeId,
            [FromBody] UpdateServiceTypeRequest request
        )
    {
        // Load the required record and related navigation data from PostgreSQL through Entity Framework Core.
        var serviceType = await _context.ServiceTypes
            .FirstOrDefaultAsync(existingServiceType =>
                existingServiceType.ServiceTypeId == serviceTypeId
            );

        // Stop the workflow when the required record or value could not be found.
        if (serviceType is null)
        {
            // Return HTTP 404 using the controller's standardized not-found response.
            return NotFound(new ApiErrorResponse
            {
                Code = "SERVICE_TYPE_NOT_FOUND",
                Message = "Service type not found.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Normalize the service code so uniqueness checks are case-consistent.
        var serviceCode = request.ServiceCode.Trim().ToUpperInvariant();
        // Trim the submitted display name before comparison and persistence.
        var name = request.Name.Trim();

        // Load the required record and related navigation data from PostgreSQL through Entity Framework Core.
        var codeExists = await _context.ServiceTypes
            .AnyAsync(existingServiceType =>
                existingServiceType.ServiceTypeId != serviceTypeId &&
                existingServiceType.ServiceCode == serviceCode
            );

        // Evaluate the next business or validation condition before continuing the workflow.
        if (codeExists)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return Conflict(new ApiErrorResponse
            {
                Code = "DUPLICATE_SERVICE_CODE",
                Message = "A service type with this service code already exists.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Load the required record and related navigation data from PostgreSQL through Entity Framework Core.
        var nameExists = await _context.ServiceTypes
            .AnyAsync(existingServiceType =>
                existingServiceType.ServiceTypeId != serviceTypeId &&
                existingServiceType.Name.ToLower() == name.ToLower()
            );

        // Evaluate the next business or validation condition before continuing the workflow.
        if (nameExists)
        {
            // Return HTTP 409 with a stable application code describing the conflicting state.
            return Conflict(new ApiErrorResponse
            {
                Code = "DUPLICATE_SERVICE_NAME",
                Message = "A service type with this name already exists.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Update `serviceType.ServiceCode` so the stored entity reflects the result of this business step.
        serviceType.ServiceCode = serviceCode;
        // Update `serviceType.Name` so the stored entity reflects the result of this business step.
        serviceType.Name = name;
        // Update `serviceType.Description` so the stored entity reflects the result of this business step.
        serviceType.Description = NormalizeOptionalValue(request.Description);
        // Update `serviceType.Category` so the stored entity reflects the result of this business step.
        serviceType.Category = request.Category;
        // Store the expected service duration used for scheduling and customer estimates.
        serviceType.EstimatedDurationMinutes =
            request.EstimatedDurationMinutes;
        // Update `serviceType.BasePrice` so the stored entity reflects the result of this business step.
        serviceType.BasePrice = request.BasePrice;
        // Update the active state without deleting the historical record.
        serviceType.IsActive = request.IsActive;
        // Refresh the modification timestamp for audit and concurrency purposes.
        serviceType.UpdatedAt = DateTimeOffset.UtcNow;

        // Persist all validated pending entity changes to PostgreSQL.
        await _context.SaveChangesAsync();

        // Map internal entities into API response DTOs so persistence-only data is not exposed.
        return Ok(
            ApiResponse<ServiceTypeResponse>.SuccessResponse(
                ToResponse(serviceType),
                "Service type updated successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Changes or removes the selected service type without violating related
    // business and historical-data rules.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - DELETE /api/admin/service-types/{serviceTypeId:guid}
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Inputs:
    // - serviceTypeId (Guid): Unique identifier of the service type being changed.
    //
    // Process:
    // 1. Queries or updates the `ServiceTypes` data through Entity Framework Core.
    // 2. Persists the validated entity changes to PostgreSQL only after all
    // preceding checks pass.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 404 when the requested record does not exist.
    [HttpDelete("{serviceTypeId:guid}")]
    public async Task<ActionResult<ApiResponse<Guid>>> DeactivateServiceType(
        Guid serviceTypeId
    )
    {
        // Load the required record and related navigation data from PostgreSQL through Entity Framework Core.
        var serviceType = await _context.ServiceTypes
            .FirstOrDefaultAsync(existingServiceType =>
                existingServiceType.ServiceTypeId == serviceTypeId &&
                existingServiceType.IsActive
            );

        // Stop the workflow when the required record or value could not be found.
        if (serviceType is null)
        {
            // Return HTTP 404 using the controller's standardized not-found response.
            return NotFound(new ApiErrorResponse
            {
                Code = "SERVICE_TYPE_NOT_FOUND",
                Message = "Active service type not found.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Update the active state without deleting the historical record.
        serviceType.IsActive = false;
        // Refresh the modification timestamp for audit and concurrency purposes.
        serviceType.UpdatedAt = DateTimeOffset.UtcNow;

        // Persist all validated pending entity changes to PostgreSQL.
        await _context.SaveChangesAsync();

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<Guid>.SuccessResponse(
                serviceTypeId,
                "Service type deactivated successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Normalizes optional user-entered text by trimming surrounding whitespace and
    // converting blank values to null before comparison or persistence.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (2 call sites).
    //
    // Inputs:
    // - value (string?): Optional text value that will be normalized before
    // persistence or comparison.
    //
    // Process:
    // 1. Checks for null or whitespace, trims meaningful text, and returns null
    // for an empty result.
    //
    // Returns:
    // - Trimmed text when a meaningful value exists; otherwise null.
    private static string? NormalizeOptionalValue(string? value)
    {
        // Return the completed helper or endpoint result to the calling code.
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    // Purpose:
    // Builds a consistent API error response for the to condition so every calling
    // endpoint returns the same status, code, message, and trace identifier.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (2 call sites).
    //
    // Inputs:
    // - serviceType (ServiceType): ServiceType entity that will be mapped into the
    // public API response contract.
    //
    // Process:
    // 1. Translates the supplied failure or error information into a stable HTTP
    // status and `ApiErrorResponse` payload.
    //
    // Returns:
    // - A newly constructed value used by the calling workflow.
    private static ServiceTypeResponse ToResponse(ServiceType serviceType)
    {
        // Return the completed helper or endpoint result to the calling code.
        return new ServiceTypeResponse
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
        };
    }
}
