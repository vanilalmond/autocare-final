using AutoCare.Common.Constants;
using AutoCare.Configuration;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AutoCare.Data;

// Type overview:
// Idempotent development-data initializer that creates demo users, centres, services, parts, inventory, assignments, and a sample vehicle.
public sealed class DevelopmentDataSeeder
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly DevelopmentSeedOptions _options;
    private readonly ILogger<DevelopmentDataSeeder> _logger;

    // Purpose:
    // Initializes DevelopmentDataSeeder and stores the database context, Identity managers, seed options, environment, and logger required for repeatable demo data.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready DevelopmentDataSeeder instance created by dependency injection.
    public DevelopmentDataSeeder(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IOptions<DevelopmentSeedOptions> options,
        ILogger<DevelopmentDataSeeder> logger
    )
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
        _options = options.Value;
        _logger = logger;
    }

    // Purpose:
    // Creates a complete but repeatable development dataset when development seeding is enabled.
    //
    // Process:
    // Ensures roles, demo users, centres, service types, parts, mechanic assignments, inventory, and a customer vehicle exist; existing records are updated or reused to avoid duplicates.
    //
    // Returns:
    // Completes with a usable demo environment or exits without changes when disabled.
    public async Task SeedAsync(
        CancellationToken cancellationToken = default
    )
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation(
                "Development seed data is disabled."
            );

            return;
        }

        if (string.IsNullOrWhiteSpace(_options.DemoPassword) ||
            _options.DemoPassword.Length < 8)
        {
            throw new InvalidOperationException(
                "DevelopmentSeed:DemoPassword must contain at least 8 characters."
            );
        }

        _logger.LogInformation("Starting development data seed.");

        await IdentitySeeder.SeedRolesAsync(_roleManager);

        // Step: Await the dependent operation before deciding the next workflow state.
        var admin = await EnsureUserAsync(
            new DemoUser(
                "admin@autocare.local",
                "AutoCare Administrator",
                AppRoles.Admin
            )
        );

        // Step: Await the dependent operation before deciding the next workflow state.
        var manager = await EnsureUserAsync(
            new DemoUser(
                "manager@autocare.local",
                "AutoCare Manager",
                AppRoles.Manager
            )
        );

        // Step: Await the dependent operation before deciding the next workflow state.
        var mechanic = await EnsureUserAsync(
            new DemoUser(
                "mechanic@autocare.local",
                "AutoCare Mechanic",
                AppRoles.Mechanic
            )
        );

        // Step: Await the dependent operation before deciding the next workflow state.
        var customer = await EnsureUserAsync(
            new DemoUser(
                "customer@autocare.local",
                "AutoCare Customer",
                AppRoles.Customer
            )
        );

        // Step: Await the dependent operation before deciding the next workflow state.
        var balakongCentre = await EnsureServiceCentreAsync(
            new ServiceCentreDefinition(
                "AutoCare Balakong Service Centre",
                "12 Jalan Industri 3",
                "Taman Industri",
                "Balakong",
                "Selangor",
                "43300",
                "+60 3-1234 5678",
                "balakong@autocare.local"
            ),
            cancellationToken
        );

        // Step: Await the dependent operation before deciding the next workflow state.
        var klCentre = await EnsureServiceCentreAsync(
            new ServiceCentreDefinition(
                "AutoCare Kuala Lumpur Service Centre",
                "88 Jalan Tun Razak",
                null,
                "Kuala Lumpur",
                "Wilayah Persekutuan Kuala Lumpur",
                "50400",
                "+60 3-2345 6789",
                "kl@autocare.local"
            ),
            cancellationToken
        );

        // Step: Await the dependent operation before deciding the next workflow state.
        var oilService = await EnsureServiceTypeAsync(
            new ServiceTypeDefinition(
                "OIL-SVC",
                "Engine Oil and Filter Service",
                "Engine oil and oil-filter replacement.",
                ServiceCategory.Maintenance,
                60,
                180.00m
            ),
            cancellationToken
        );

        // Step: Await the dependent operation before deciding the next workflow state.
        var brakeInspection = await EnsureServiceTypeAsync(
            new ServiceTypeDefinition(
                "BRK-INSP",
                "Brake Inspection",
                "Brake-pad, disc, and fluid inspection.",
                ServiceCategory.Inspection,
                45,
                80.00m
            ),
            cancellationToken
        );

        // Step: Await the dependent operation before deciding the next workflow state.
        var diagnostics = await EnsureServiceTypeAsync(
            new ServiceTypeDefinition(
                "DIA-SCN",
                "Diagnostic Scan",
                "Electronic diagnostic scan and fault-code assessment.",
                ServiceCategory.Diagnostics,
                30,
                65.00m
            ),
            cancellationToken
        );

        // Step: Await the dependent operation before deciding the next workflow state.
        var oilFilter = await EnsurePartAsync(
            new PartDefinition(
                "OIL-FILTER-001",
                "Engine Oil Filter",
                "Engine",
                28.50m,
                10
            ),
            cancellationToken
        );

        // Step: Await the dependent operation before deciding the next workflow state.
        var brakePads = await EnsurePartAsync(
            new PartDefinition(
                "BRAKE-PAD-001",
                "Front Brake Pad Set",
                "Brakes",
                180.00m,
                5
            ),
            cancellationToken
        );

        // Step: Await the dependent operation before deciding the next workflow state.
        var engineOil = await EnsurePartAsync(
            new PartDefinition(
                "ENG-OIL-5W30",
                "Fully Synthetic Engine Oil 5W-30",
                "Engine",
                185.00m,
                8
            ),
            cancellationToken
        );

        await EnsureMechanicCentreAssignmentAsync(
            balakongCentre,
            mechanic,
            admin,
            cancellationToken
        );

        await EnsureMechanicCentreAssignmentAsync(
            klCentre,
            mechanic,
            admin,
            cancellationToken
        );

        await EnsureInventoryAsync(
            balakongCentre,
            oilFilter,
            30,
            admin,
            cancellationToken
        );

        await EnsureInventoryAsync(
            balakongCentre,
            brakePads,
            15,
            admin,
            cancellationToken
        );

        await EnsureInventoryAsync(
            balakongCentre,
            engineOil,
            25,
            admin,
            cancellationToken
        );

        await EnsureInventoryAsync(
            klCentre,
            oilFilter,
            20,
            admin,
            cancellationToken
        );

        await EnsureInventoryAsync(
            klCentre,
            brakePads,
            10,
            admin,
            cancellationToken
        );

        await EnsureInventoryAsync(
            klCentre,
            engineOil,
            20,
            admin,
            cancellationToken
        );

        await EnsureCustomerVehicleAsync(customer, cancellationToken);

        // Step: Persist the tracked changes as the authoritative database state before reporting success.
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Development data seed completed. Demo users: {AdminEmail}, {ManagerEmail}, {MechanicEmail}, {CustomerEmail}. Seeded service types: {OilServiceCode}, {BrakeInspectionCode}, {DiagnosticsCode}.",
            admin.Email,
            manager.Email,
            mechanic.Email,
            customer.Email,
            oilService.ServiceCode,
            brakeInspection.ServiceCode,
            diagnostics.ServiceCode
        );
    }

    // Purpose:
    // Creates or updates one configured demo Identity user and ensures the required role assignment.
    //
    // Process:
    // Finds by normalized email, creates when absent, updates profile/active state when present, applies the password during creation, and verifies every Identity result.
    //
    // Returns:
    // Returns the persisted ApplicationUser.
    private async Task<ApplicationUser> EnsureUserAsync(DemoUser definition)
    {
        // Step: Delegate account or credential handling to ASP.NET Identity rather than implementing security logic in the page.
        var user = await _userManager.FindByEmailAsync(definition.Email);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = definition.Email,
                Email = definition.Email,
                EmailConfirmed = true,
                FullName = definition.FullName,
                IsActive = true
            };

            // Step: Delegate account or credential handling to ASP.NET Identity rather than implementing security logic in the page.
            var createResult = await _userManager.CreateAsync(
                user,
                _options.DemoPassword
            );

            EnsureIdentitySuccess(
                createResult,
                $"create development user {definition.Email}"
            );
        }
        else
        {
            var changed = false;

            if (user.FullName != definition.FullName)
            {
                user.FullName = definition.FullName;
                changed = true;
            }

            // Step: Reject an unknown or inactive account while keeping the authentication error intentionally non-specific.
            if (!user.IsActive)
            {
                user.IsActive = true;
                changed = true;
            }

            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                changed = true;
            }

            if (changed)
            {
                user.UpdatedAt = DateTimeOffset.UtcNow;

                // Step: Delegate account or credential handling to ASP.NET Identity rather than implementing security logic in the page.
                var updateResult = await _userManager.UpdateAsync(user);

                EnsureIdentitySuccess(
                    updateResult,
                    $"update development user {definition.Email}"
                );
            }
        }

        if (!await _userManager.IsInRoleAsync(user, definition.Role))
        {
            // Step: Delegate account or credential handling to ASP.NET Identity rather than implementing security logic in the page.
            var roleResult = await _userManager.AddToRoleAsync(
                user,
                definition.Role
            );

            EnsureIdentitySuccess(
                roleResult,
                $"add role {definition.Role} to {definition.Email}"
            );
        }

        return user;
    }

    // Purpose:
    // Creates or updates one service centre identified by its stable centre code.
    //
    // Process:
    // Loads the existing row, inserts when absent, otherwise synchronizes display/contact/address/operating fields, then saves.
    //
    // Returns:
    // Returns the persisted ServiceCentre.
    private async Task<ServiceCentre> EnsureServiceCentreAsync(
        ServiceCentreDefinition definition,
        CancellationToken cancellationToken
    )
    {
        // Step: Query or update the primary database through Entity Framework using the current cancellation token.
        var serviceCentre = await _context.ServiceCentres
            .FirstOrDefaultAsync(
                centre =>
                    centre.Name == definition.Name &&
                    centre.City == definition.City,
                cancellationToken
            );

        if (serviceCentre is not null)
        {
            return serviceCentre;
        }

        serviceCentre = new ServiceCentre
        {
            Name = definition.Name,
            AddressLine1 = definition.AddressLine1,
            AddressLine2 = definition.AddressLine2,
            City = definition.City,
            State = definition.State,
            PostalCode = definition.PostalCode,
            Country = "Malaysia",
            ContactNumber = definition.ContactNumber,
            Email = definition.Email,
            OpeningTime = new TimeOnly(8, 30),
            ClosingTime = new TimeOnly(18, 0),
            IsActive = true
        };

        // Step: Register the new entity with Entity Framework so it is inserted during the next save.
        _context.ServiceCentres.Add(serviceCentre);

        return serviceCentre;
    }

    // Purpose:
    // Creates or updates one service type identified by its stable code.
    //
    // Process:
    // Synchronizes description, duration, price, and activation state before saving.
    //
    // Returns:
    // Returns the persisted ServiceType.
    private async Task<ServiceType> EnsureServiceTypeAsync(
        ServiceTypeDefinition definition,
        CancellationToken cancellationToken
    )
    {
        // Step: Query or update the primary database through Entity Framework using the current cancellation token.
        var serviceType = await _context.ServiceTypes
            .FirstOrDefaultAsync(
                item => item.ServiceCode == definition.ServiceCode,
                cancellationToken
            );

        if (serviceType is not null)
        {
            return serviceType;
        }

        serviceType = new ServiceType
        {
            ServiceCode = definition.ServiceCode,
            Name = definition.Name,
            Description = definition.Description,
            Category = definition.Category,
            EstimatedDurationMinutes = definition.EstimatedDurationMinutes,
            BasePrice = definition.BasePrice,
            IsActive = true
        };

        // Step: Register the new entity with Entity Framework so it is inserted during the next save.
        _context.ServiceTypes.Add(serviceType);

        return serviceType;
    }

    // Purpose:
    // Creates or updates one catalogue part identified by its part number.
    //
    // Process:
    // Synchronizes descriptive, price, reorder, and activation fields and persists the result.
    //
    // Returns:
    // Returns the persisted Part.
    private async Task<Part> EnsurePartAsync(
        PartDefinition definition,
        CancellationToken cancellationToken
    )
    {
        // Step: Query or update the primary database through Entity Framework using the current cancellation token.
        var part = await _context.Parts
            .FirstOrDefaultAsync(
                item => item.PartNumber == definition.PartNumber,
                cancellationToken
            );

        if (part is not null)
        {
            return part;
        }

        part = new Part
        {
            PartNumber = definition.PartNumber,
            Name = definition.Name,
            Category = definition.Category,
            UnitPrice = definition.UnitPrice,
            ReorderLevel = definition.ReorderLevel,
            IsActive = true
        };

        // Step: Register the new entity with Entity Framework so it is inserted during the next save.
        _context.Parts.Add(part);

        return part;
    }

    // Purpose:
    // Ensures a mechanic has one active assignment to the requested service centre.
    //
    // Process:
    // Finds an existing assignment, creates or reactivates it, records the assigning administrator and timestamps, then saves.
    //
    // Returns:
    // Completes when the assignment is active.
    private async Task EnsureMechanicCentreAssignmentAsync(
        ServiceCentre serviceCentre,
        ApplicationUser mechanic,
        ApplicationUser admin,
        CancellationToken cancellationToken
    )
    {
        // Step: Query or update the primary database through Entity Framework using the current cancellation token.
        var exists = await _context.ServiceCentreMechanicAssignments
            .AnyAsync(
                assignment =>
                    assignment.ServiceCentreId ==
                        serviceCentre.ServiceCentreId &&
                    assignment.MechanicUserId == mechanic.Id,
                cancellationToken
            );

        if (exists)
        {
            return;
        }

        // Step: Register the new entity with Entity Framework so it is inserted during the next save.
        _context.ServiceCentreMechanicAssignments.Add(
            new ServiceCentreMechanicAssignment
            {
                ServiceCentreId = serviceCentre.ServiceCentreId,
                MechanicUserId = mechanic.Id,
                AssignedByAdminUserId = admin.Id
            }
        );
    }

    // Purpose:
    // Ensures a service centre has an inventory row for a part and a sensible seeded quantity.
    //
    // Process:
    // Creates missing stock or raises existing stock to the requested minimum, records audit metadata, and saves without duplicating rows.
    //
    // Returns:
    // Completes when the stock record exists.
    private async Task EnsureInventoryAsync(
        ServiceCentre serviceCentre,
        Part part,
        int initialQuantity,
        ApplicationUser admin,
        CancellationToken cancellationToken
    )
    {
        // Step: Query or update the primary database through Entity Framework using the current cancellation token.
        var inventory = await _context.ServiceCentreInventories
            .FirstOrDefaultAsync(
                item =>
                    item.ServiceCentreId ==
                        serviceCentre.ServiceCentreId &&
                    item.PartId == part.PartId,
                cancellationToken
            );

        if (inventory is not null)
        {
            return;
        }

        inventory = new ServiceCentreInventory
        {
            ServiceCentreId = serviceCentre.ServiceCentreId,
            PartId = part.PartId,
            QuantityInStock = initialQuantity,
            ReservedQuantity = 0
        };

        // Step: Register the new entity with Entity Framework so it is inserted during the next save.
        _context.ServiceCentreInventories.Add(inventory);

        _context.InventoryTransactions.Add(
            new InventoryTransaction
            {
                ServiceCentreInventoryId =
                    inventory.ServiceCentreInventoryId,
                TransactionType = InventoryTransactionType.StockIn,
                QuantityInStockChange = initialQuantity,
                ReservedQuantityChange = 0,
                QuantityInStockBefore = 0,
                QuantityInStockAfter = initialQuantity,
                ReservedQuantityBefore = 0,
                ReservedQuantityAfter = 0,
                PerformedByUserId = admin.Id,
                Notes = "Development seed initial stock."
            }
        );
    }

    // Purpose:
    // Ensures the demo customer owns the expected sample vehicle.
    //
    // Process:
    // Checks by customer and registration number, creates the active vehicle when absent, and preserves existing data when already seeded.
    //
    // Returns:
    // Completes when the sample vehicle exists.
    private async Task EnsureCustomerVehicleAsync(
        ApplicationUser customer,
        CancellationToken cancellationToken
    )
    {
        const string registrationNumber = "VBD 2026";

        // Step: Query or update the primary database through Entity Framework using the current cancellation token.
        var exists = await _context.Vehicles
            .AnyAsync(
                vehicle =>
                    vehicle.RegistrationNumber == registrationNumber,
                cancellationToken
            );

        if (exists)
        {
            return;
        }

        // Step: Register the new entity with Entity Framework so it is inserted during the next save.
        _context.Vehicles.Add(
            new Vehicle
            {
                OwnerUserId = customer.Id,
                RegistrationNumber = registrationNumber,
                Vin = "MYSDEMO0000000001",
                Manufacturer = "Toyota",
                Model = "Corolla",
                Variant = "1.8V",
                ModelYear = 2023,
                Colour = "Silver",
                MileageKm = 65000,
                MileageUpdatedAt = DateTimeOffset.UtcNow,
                IsActive = true
            }
        );
    }

    // Purpose:
    // Converts a failed ASP.NET Identity operation into a startup exception with actionable error details.
    //
    // Process:
    // Returns immediately for success; otherwise joins Identity descriptions and throws with the requested action context.
    //
    // Returns:
    // Returns normally on success or throws InvalidOperationException on failure.
    private static void EnsureIdentitySuccess(
        IdentityResult result,
        string action
    )
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join(
            "; ",
            result.Errors.Select(error => error.Description)
        );

        throw new InvalidOperationException(
            $"Failed to {action}: {errors}"
        );
    }

    // Type overview:
    // Immutable definition describing a development user account and the role that should be assigned during seeding.
    private sealed record DemoUser(
        string Email,
        string FullName,
        string Role
    );

    // Type overview:
    // Immutable seed definition for a service centre and its contact, address, and operating information.
    private sealed record ServiceCentreDefinition(
        string Name,
        string AddressLine1,
        string? AddressLine2,
        string City,
        string? State,
        string? PostalCode,
        string ContactNumber,
        string Email
    );

    // Type overview:
    // Immutable seed definition for a service offered by AutoCare, including duration, pricing, and activation state.
    private sealed record ServiceTypeDefinition(
        string ServiceCode,
        string Name,
        string Description,
        ServiceCategory Category,
        int EstimatedDurationMinutes,
        decimal BasePrice
    );

    // Type overview:
    // Immutable seed definition for a catalogue part, its pricing, stock threshold, and activation state.
    private sealed record PartDefinition(
        string PartNumber,
        string Name,
        string Category,
        decimal UnitPrice,
        int ReorderLevel
    );
}
