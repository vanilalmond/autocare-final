using AutoCare.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Data;

// Type overview:
// Entity Framework Core and ASP.NET Identity database context that defines AutoCare tables, relationships, indexes, constraints, and date normalization.
public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole, string>
{
    // Entity Framework query and unit-of-work entry point for Vehicle rows in the AutoCare database.
    public DbSet<Vehicle> Vehicles { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for ServiceType rows in the AutoCare database.
    public DbSet<ServiceType> ServiceTypes { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for ServiceCentre rows in the AutoCare database.
    public DbSet<ServiceCentre> ServiceCentres { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for Part rows in the AutoCare database.
    public DbSet<Part> Parts { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for ServiceCentreInventory rows in the AutoCare database.
    public DbSet<ServiceCentreInventory>
        ServiceCentreInventories { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for InventoryTransaction rows in the AutoCare database.
    public DbSet<InventoryTransaction>
        InventoryTransactions { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for AdditionalRepairPartReservation rows in the AutoCare database.
    public DbSet<AdditionalRepairPartReservation>
        AdditionalRepairPartReservations { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for ServiceCentreMechanicAssignment rows in the AutoCare database.
    public DbSet<ServiceCentreMechanicAssignment>
        ServiceCentreMechanicAssignments { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for ServiceBooking rows in the AutoCare database.
    public DbSet<ServiceBooking> ServiceBookings { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for BookingServiceItem rows in the AutoCare database.
    public DbSet<BookingServiceItem> BookingServiceItems { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for BookingAssignment rows in the AutoCare database.
    public DbSet<BookingAssignment> BookingAssignments { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for ServiceProgressUpdate rows in the AutoCare database.
    public DbSet<ServiceProgressUpdate> ServiceProgressUpdates { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for Invoice rows in the AutoCare database.
    public DbSet<Invoice> Invoices { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for InvoiceLineItem rows in the AutoCare database.
    public DbSet<InvoiceLineItem> InvoiceLineItems { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for PaymentTransaction rows in the AutoCare database.
    public DbSet<PaymentTransaction> PaymentTransactions { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for ServiceFeedback rows in the AutoCare database.
    public DbSet<ServiceFeedback> ServiceFeedbacks { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for MediaAsset rows in the AutoCare database.
    public DbSet<MediaAsset> MediaAssets { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for AdditionalRepairRecommendation rows in the AutoCare database.
    public DbSet<AdditionalRepairRecommendation>
        AdditionalRepairRecommendations { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for AdditionalRepairRecommendationItem rows in the AutoCare database.
    public DbSet<AdditionalRepairRecommendationItem>
        AdditionalRepairRecommendationItems { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for BookingRescheduleRequest rows in the AutoCare database.
    public DbSet<BookingRescheduleRequest>
        BookingRescheduleRequests { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for InAppNotification rows in the AutoCare database.
    public DbSet<InAppNotification> InAppNotifications { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for MaintenanceReminder rows in the AutoCare database.
    public DbSet<MaintenanceReminder> MaintenanceReminders { get; set; } = null!;

    // Entity Framework query and unit-of-work entry point for EmailOtpChallenge rows in the AutoCare database.
    public DbSet<EmailOtpChallenge> EmailOtpChallenges { get; set; } = null!;

    // Purpose:
    // Initializes ApplicationDbContext and stores Entity Framework options containing the configured database provider and connection settings.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready ApplicationDbContext instance created by dependency injection.
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options
    ) : base(options)
    {
    }

    // Purpose:
    // Defines the complete Entity Framework model for AutoCare and ASP.NET Identity.
    //
    // Process:
    // Calls the Identity base configuration, then configures table names, keys, required fields, lengths, enum conversions, defaults, indexes, unique constraints, decimal precision, relationships, delete behaviors, and filtered indexes for each entity.
    //
    // Returns:
    // Completes model metadata construction used by migrations and runtime database operations.
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Step: Configure the database mapping, constraints, indexes, and relationships for ApplicationUser.
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.FullName)
                .HasMaxLength(120)
                .HasDefaultValue(string.Empty)
                .IsRequired();

            entity.Property(user => user.IsActive)
                .HasDefaultValue(true);

            entity.Property(user => user.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(user => user.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for EmailOtpChallenge.
        builder.Entity<EmailOtpChallenge>(entity =>
        {
            entity.ToTable("email_otp_challenges");

            entity.HasKey(challenge => challenge.EmailOtpChallengeId);

            entity.Property(challenge => challenge.Purpose)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(challenge => challenge.Email)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(challenge => challenge.CodeHash)
                .HasMaxLength(128)
                .IsRequired();

            entity.Property(challenge => challenge.PendingFullName)
                .HasMaxLength(120);

            entity.Property(challenge => challenge.PendingPhoneNumber)
                .HasMaxLength(30);

            entity.Property(challenge => challenge.PendingPasswordHash)
                .HasMaxLength(512);

            entity.Property(challenge => challenge.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(challenge => challenge.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(challenge => new
            {
                challenge.Purpose,
                challenge.Email,
                challenge.ConsumedAt,
                challenge.ExpiresAt
            });

            entity.HasIndex(challenge => new
            {
                challenge.UserId,
                challenge.Purpose
            });

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(challenge => challenge.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for Vehicle.
        builder.Entity<Vehicle>(entity =>
        {
            entity.ToTable("vehicles");

            entity.HasKey(vehicle => vehicle.VehicleId);

            entity.Property(vehicle => vehicle.RegistrationNumber)
                .HasMaxLength(20)
                .IsRequired();

            entity.HasIndex(vehicle => vehicle.RegistrationNumber)
                .IsUnique();

            entity.Property(vehicle => vehicle.Manufacturer)
                .HasMaxLength(80)
                .IsRequired();

            entity.Property(vehicle => vehicle.Model)
                .HasMaxLength(80)
                .IsRequired();

            entity.Property(vehicle => vehicle.Variant)
                .HasMaxLength(80);

            entity.Property(vehicle => vehicle.Colour)
                .HasMaxLength(40);

            entity.Property(vehicle => vehicle.IsActive)
                .HasDefaultValue(true);

            entity.Property(vehicle => vehicle.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(vehicle => vehicle.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(vehicle => vehicle.OwnerUser)
                .WithMany(user => user.Vehicles)
                .HasForeignKey(vehicle => vehicle.OwnerUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(vehicle => vehicle.OwnerUserId);
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for ServiceType.
        builder.Entity<ServiceType>(entity =>
        {
            entity.ToTable("service_types");

            entity.HasKey(serviceType => serviceType.ServiceTypeId);

            entity.Property(serviceType => serviceType.ServiceCode)
                .HasMaxLength(30)
                .IsRequired();

            entity.HasIndex(serviceType => serviceType.ServiceCode)
                .IsUnique();

            entity.Property(serviceType => serviceType.Name)
                .HasMaxLength(120)
                .IsRequired();

            entity.HasIndex(serviceType => serviceType.Name)
                .IsUnique();

            entity.Property(serviceType => serviceType.Description)
                .HasMaxLength(500);

            entity.Property(serviceType => serviceType.Category)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(serviceType => serviceType.BasePrice)
                .HasPrecision(10, 2);

            entity.Property(serviceType => serviceType.IsActive)
                .HasDefaultValue(true);

            entity.Property(serviceType => serviceType.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(serviceType => serviceType.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");
        });


        // Step: Configure the database mapping, constraints, indexes, and relationships for ServiceCentre.
        builder.Entity<ServiceCentre>(entity =>
        {
            entity.ToTable("service_centres");

            entity.HasKey(serviceCentre => serviceCentre.ServiceCentreId);

            entity.Property(serviceCentre => serviceCentre.Name)
                .HasMaxLength(120)
                .IsRequired();

            entity.Property(serviceCentre => serviceCentre.AddressLine1)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(serviceCentre => serviceCentre.AddressLine2)
                .HasMaxLength(150);

            entity.Property(serviceCentre => serviceCentre.City)
                .HasMaxLength(80)
                .IsRequired();

            entity.Property(serviceCentre => serviceCentre.State)
                .HasMaxLength(80);

            entity.Property(serviceCentre => serviceCentre.PostalCode)
                .HasMaxLength(20);

            entity.Property(serviceCentre => serviceCentre.Country)
                .HasMaxLength(80)
                .IsRequired();

            entity.Property(serviceCentre => serviceCentre.ContactNumber)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(serviceCentre => serviceCentre.Email)
                .HasMaxLength(256);

            entity.Property(serviceCentre => serviceCentre.IsActive)
                .HasDefaultValue(true);

            entity.Property(serviceCentre => serviceCentre.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(serviceCentre => serviceCentre.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(serviceCentre => new
            {
                serviceCentre.IsActive,
                serviceCentre.City,
                serviceCentre.Name
            });

            entity.HasIndex(serviceCentre => serviceCentre.Name);
        });


        // Step: Configure the database mapping, constraints, indexes, and relationships for ServiceCentreMechanicAssignment.
        builder.Entity<ServiceCentreMechanicAssignment>(entity =>
        {
            entity.ToTable("service_centre_mechanic_assignments");

            entity.HasKey(assignment =>
                assignment.ServiceCentreMechanicAssignmentId
            );

            entity.Property(assignment => assignment.AssignedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(assignment => new
            {
                assignment.ServiceCentreId,
                assignment.MechanicUserId
            })
                .IsUnique();

            entity.HasIndex(assignment => assignment.MechanicUserId);

            entity.HasIndex(assignment => assignment.AssignedByAdminUserId);

            entity.HasOne(assignment => assignment.ServiceCentre)
                .WithMany(serviceCentre => serviceCentre.MechanicAssignments)
                .HasForeignKey(assignment => assignment.ServiceCentreId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(assignment => assignment.MechanicUser)
                .WithMany(user => user.ServiceCentreMechanicAssignments)
                .HasForeignKey(assignment => assignment.MechanicUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(assignment => assignment.AssignedByAdminUser)
                .WithMany(user =>
                    user.CreatedServiceCentreMechanicAssignments
                )
                .HasForeignKey(assignment =>
                    assignment.AssignedByAdminUserId
                )
                .OnDelete(DeleteBehavior.Restrict);
        });


        // Step: Configure the database mapping, constraints, indexes, and relationships for Part.
        builder.Entity<Part>(entity =>
        {
            entity.ToTable("parts");

            entity.HasKey(part => part.PartId);

            entity.Property(part => part.PartNumber)
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(part => part.PartNumber)
                .IsUnique();

            entity.Property(part => part.Name)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(part => part.Category)
                .HasMaxLength(80);

            entity.Property(part => part.UnitPrice)
                .HasPrecision(12, 2);

            entity.Property(part => part.IsActive)
                .HasDefaultValue(true);

            entity.Property(part => part.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(part => part.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(part => new
            {
                part.IsActive,
                part.Name
            });

            entity.HasIndex(part => part.Category);
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for ServiceCentreInventory.
        builder.Entity<ServiceCentreInventory>(entity =>
        {
            entity.ToTable("service_centre_inventories");

            entity.HasKey(inventory =>
                inventory.ServiceCentreInventoryId
            );

            entity.Property(inventory => inventory.QuantityInStock)
                .HasDefaultValue(0);

            entity.Property(inventory => inventory.ReservedQuantity)
                .HasDefaultValue(0);

            entity.Property(inventory => inventory.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(inventory => inventory.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(inventory => new
            {
                inventory.ServiceCentreId,
                inventory.PartId
            })
                .IsUnique();

            entity.HasIndex(inventory => new
            {
                inventory.ServiceCentreId,
                inventory.UpdatedAt
            });

            entity.HasIndex(inventory => inventory.PartId);

            entity.HasOne(inventory => inventory.ServiceCentre)
                .WithMany(serviceCentre => serviceCentre.InventoryItems)
                .HasForeignKey(inventory => inventory.ServiceCentreId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(inventory => inventory.Part)
                .WithMany(part => part.ServiceCentreInventories)
                .HasForeignKey(inventory => inventory.PartId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        // Step: Configure the database mapping, constraints, indexes, and relationships for InventoryTransaction.
        builder.Entity<InventoryTransaction>(entity =>
        {
            entity.ToTable("inventory_transactions");

            entity.HasKey(transaction => transaction.InventoryTransactionId);

            entity.Property(transaction => transaction.TransactionType)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(transaction => transaction.Notes)
                .HasMaxLength(500);

            entity.Property(transaction => transaction.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(transaction => new
            {
                transaction.ServiceCentreInventoryId,
                transaction.CreatedAt
            });

            entity.HasIndex(transaction => transaction.BookingId);

            entity.HasIndex(transaction =>
                transaction.AdditionalRepairRecommendationId
            );

            entity.HasIndex(transaction => transaction.PerformedByUserId);

            entity.HasIndex(transaction => transaction.TransactionType);

            entity.HasOne(transaction => transaction.ServiceCentreInventory)
                .WithMany(inventory => inventory.Transactions)
                .HasForeignKey(transaction =>
                    transaction.ServiceCentreInventoryId
                )
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(transaction => transaction.Booking)
                .WithMany(booking => booking.InventoryTransactions)
                .HasForeignKey(transaction => transaction.BookingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(transaction =>
                    transaction.AdditionalRepairRecommendation
                )
                .WithMany(recommendation =>
                    recommendation.InventoryTransactions
                )
                .HasForeignKey(transaction =>
                    transaction.AdditionalRepairRecommendationId
                )
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(transaction => transaction.PerformedByUser)
                .WithMany(user => user.PerformedInventoryTransactions)
                .HasForeignKey(transaction =>
                    transaction.PerformedByUserId
                )
                .OnDelete(DeleteBehavior.Restrict);
        });


        // Step: Configure the database mapping, constraints, indexes, and relationships for AdditionalRepairPartReservation.
        builder.Entity<AdditionalRepairPartReservation>(entity =>
        {
            entity.ToTable("additional_repair_part_reservations");

            entity.HasKey(reservation =>
                reservation.AdditionalRepairPartReservationId
            );

            entity.Property(reservation => reservation.QuantityReserved)
                .IsRequired();

            entity.Property(reservation => reservation.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(reservation => reservation.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(reservation => reservation.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // One recommendation item can reserve inventory only once.
            entity.HasIndex(reservation =>
                reservation.AdditionalRepairRecommendationItemId
            )
                .IsUnique();

            entity.HasIndex(reservation => new
            {
                reservation.ServiceCentreInventoryId,
                reservation.Status
            });

            entity.HasOne(reservation => reservation.RecommendationItem)
                .WithOne(item => item.PartReservation)
                .HasForeignKey<AdditionalRepairPartReservation>(
                    reservation =>
                        reservation.AdditionalRepairRecommendationItemId
                )
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(reservation => reservation.ServiceCentreInventory)
                .WithMany(inventory => inventory.PartReservations)
                .HasForeignKey(reservation =>
                    reservation.ServiceCentreInventoryId
                )
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for ServiceBooking.
        builder.Entity<ServiceBooking>(entity =>
        {
            entity.ToTable("service_bookings");

            entity.HasKey(booking => booking.BookingId);

            entity.Property(booking => booking.BookingReference)
                .HasMaxLength(40)
                .IsRequired();

            entity.HasIndex(booking => booking.BookingReference)
                .IsUnique();

            entity.Property(booking => booking.Status)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(booking => booking.CustomerNotes)
                .HasMaxLength(1000);

            entity.Property(booking => booking.AdminNotes)
                .HasMaxLength(1000);

            entity.Property(booking => booking.CancellationReason)
                .HasMaxLength(500);

            entity.Property(booking => booking.RejectionReason)
                .HasMaxLength(500);

            entity.Property(booking => booking.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(booking => booking.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(booking => booking.CustomerUser)
                .WithMany(user => user.ServiceBookings)
                .HasForeignKey(booking => booking.CustomerUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(booking => booking.Vehicle)
                .WithMany(vehicle => vehicle.ServiceBookings)
                .HasForeignKey(booking => booking.VehicleId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(booking => booking.ServiceCentre)
                .WithMany(serviceCentre => serviceCentre.ServiceBookings)
                .HasForeignKey(booking => booking.ServiceCentreId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(booking => booking.CustomerUserId);

            entity.HasIndex(booking => booking.VehicleId);

            entity.HasIndex(booking => booking.ServiceCentreId);

            entity.HasIndex(booking => new
            {
                booking.Status,
                booking.RequestedAppointmentAt
            });
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for BookingServiceItem.
        builder.Entity<BookingServiceItem>(entity =>
        {
            entity.ToTable("booking_service_items");

            entity.HasKey(item => item.BookingServiceItemId);

            entity.Property(item => item.ServiceCodeSnapshot)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(item => item.ServiceNameSnapshot)
                .HasMaxLength(120)
                .IsRequired();

            entity.Property(item => item.BasePriceAtBooking)
                .HasPrecision(10, 2);

            entity.Property(item => item.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(item => new
            {
                item.BookingId,
                item.ServiceTypeId
            }).IsUnique();

            entity.HasOne(item => item.ServiceBooking)
                .WithMany(booking => booking.BookingServiceItems)
                .HasForeignKey(item => item.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(item => item.ServiceType)
                .WithMany(serviceType => serviceType.BookingServiceItems)
                .HasForeignKey(item => item.ServiceTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for BookingAssignment.
        builder.Entity<BookingAssignment>(entity =>
        {
            entity.ToTable("booking_assignments");

            entity.HasKey(assignment => assignment.BookingAssignmentId);

            entity.Property(assignment => assignment.AssignmentNotes)
                .HasMaxLength(500);

            entity.Property(assignment => assignment.AssignedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(assignment => assignment.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(assignment => assignment.BookingId)
                .IsUnique();

            entity.HasIndex(assignment => assignment.MechanicUserId);

            entity.HasOne(assignment => assignment.Booking)
                .WithOne(booking => booking.Assignment)
                .HasForeignKey<BookingAssignment>(
                    assignment => assignment.BookingId
                )
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(assignment => assignment.MechanicUser)
                .WithMany(user => user.MechanicAssignments)
                .HasForeignKey(assignment => assignment.MechanicUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(assignment => assignment.AssignedByUser)
                .WithMany(user => user.AdminAssignments)
                .HasForeignKey(assignment => assignment.AssignedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for ServiceProgressUpdate.
        builder.Entity<ServiceProgressUpdate>(entity =>
        {
            entity.ToTable("service_progress_updates");

            entity.HasKey(update => update.ServiceProgressUpdateId);

            entity.Property(update => update.Status)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(update => update.Notes)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(update => update.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(update => new
            {
                update.BookingId,
                update.CreatedAt
            });

            entity.HasIndex(update => update.MechanicUserId);

            entity.HasOne(update => update.Booking)
                .WithMany(booking => booking.ProgressUpdates)
                .HasForeignKey(update => update.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(update => update.MechanicUser)
                .WithMany(user => user.MechanicProgressUpdates)
                .HasForeignKey(update => update.MechanicUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for Invoice.
        builder.Entity<Invoice>(entity =>
        {
            entity.ToTable("invoices");

            entity.HasKey(invoice => invoice.InvoiceId);

            entity.Property(invoice => invoice.InvoiceNumber)
                .HasMaxLength(40)
                .IsRequired();

            entity.HasIndex(invoice => invoice.InvoiceNumber)
                .IsUnique();

            entity.HasIndex(invoice => invoice.BookingId)
                .IsUnique();

            entity.Property(invoice => invoice.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(invoice => invoice.CurrencyCode)
                .HasMaxLength(3)
                .HasDefaultValue("MYR")
                .IsRequired();

            entity.Property(invoice => invoice.Subtotal)
                .HasPrecision(10, 2);

            entity.Property(invoice => invoice.TaxAmount)
                .HasPrecision(10, 2);

            entity.Property(invoice => invoice.TotalAmount)
                .HasPrecision(10, 2);

            entity.Property(invoice => invoice.PaymentReference)
                .HasMaxLength(100);

            entity.Property(invoice => invoice.Notes)
                .HasMaxLength(500);

            entity.Property(invoice => invoice.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(invoice => invoice.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(invoice => invoice.Booking)
                .WithOne(booking => booking.Invoice)
                .HasForeignKey<Invoice>(invoice => invoice.BookingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(invoice => invoice.IssuedByUser)
                .WithMany(user => user.IssuedInvoices)
                .HasForeignKey(invoice => invoice.IssuedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(invoice => invoice.IssuedByUserId);
        });


        // Step: Configure the database mapping, constraints, indexes, and relationships for PaymentTransaction.
        builder.Entity<PaymentTransaction>(entity =>
        {
            entity.ToTable("payment_transactions");

            entity.HasKey(payment => payment.PaymentTransactionId);

            entity.Property(payment => payment.PaymentAttemptReference)
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(payment => payment.PaymentAttemptReference)
                .IsUnique();

            entity.Property(payment => payment.PaymentProvider)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(payment => payment.ProviderPaymentReference)
                .HasMaxLength(120);

            entity.Property(payment => payment.ProviderOrderReference)
                .HasMaxLength(120);

            entity.Property(payment => payment.IdempotencyKey)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(payment => payment.IdempotencyKey)
                .IsUnique();

            entity.Property(payment => payment.Amount)
                .HasPrecision(12, 2)
                .IsRequired();

            entity.Property(payment => payment.CurrencyCode)
                .HasMaxLength(3)
                .IsRequired();

            entity.Property(payment => payment.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(payment => payment.FailureCode)
                .HasMaxLength(100);

            entity.Property(payment => payment.FailureMessage)
                .HasMaxLength(500);

            entity.Property(payment => payment.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(payment => payment.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(payment => new
            {
                payment.InvoiceId,
                payment.CreatedAt
            });

            entity.HasIndex(payment => new
            {
                payment.InitiatedByUserId,
                payment.CreatedAt
            });

            entity.HasIndex(payment => payment.Status);

            entity.HasIndex(payment => new
            {
                payment.PaymentProvider,
                payment.ProviderPaymentReference
            })
                .IsUnique();

            entity.HasOne(payment => payment.Invoice)
                .WithMany(invoice => invoice.PaymentTransactions)
                .HasForeignKey(payment => payment.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(payment => payment.InitiatedByUser)
                .WithMany(user => user.InitiatedPaymentTransactions)
                .HasForeignKey(payment => payment.InitiatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for InvoiceLineItem.
        builder.Entity<InvoiceLineItem>(entity =>
        {
            entity.ToTable("invoice_line_items");

            entity.HasKey(lineItem => lineItem.InvoiceLineItemId);

            entity.Property(lineItem => lineItem.Description)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(lineItem => lineItem.UnitPrice)
                .HasPrecision(10, 2);

            entity.Property(lineItem => lineItem.LineTotal)
                .HasPrecision(10, 2);

            entity.Property(lineItem => lineItem.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(lineItem => lineItem.InvoiceId);

            entity.HasOne(lineItem => lineItem.Invoice)
                .WithMany(invoice => invoice.InvoiceLineItems)
                .HasForeignKey(lineItem => lineItem.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for ServiceFeedback.
        builder.Entity<ServiceFeedback>(entity =>
        {
            entity.ToTable("service_feedbacks");

            entity.HasKey(feedback => feedback.ServiceFeedbackId);

            entity.Property(feedback => feedback.Comments)
                .HasMaxLength(1000);

            entity.Property(feedback => feedback.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(feedback => feedback.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(feedback => feedback.BookingId)
                .IsUnique();

            entity.HasIndex(feedback => feedback.CustomerUserId);

            entity.HasOne(feedback => feedback.Booking)
                .WithOne(booking => booking.Feedback)
                .HasForeignKey<ServiceFeedback>(
                    feedback => feedback.BookingId
                )
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(feedback => feedback.CustomerUser)
                .WithMany(user => user.ServiceFeedbacks)
                .HasForeignKey(feedback => feedback.CustomerUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for MediaAsset.
        builder.Entity<MediaAsset>(entity =>
        {
            entity.ToTable("media_assets");

            entity.HasKey(asset => asset.MediaAssetId);

            entity.Property(asset => asset.OwnerType)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(asset => asset.Purpose)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(asset => asset.Status)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(asset => asset.OriginalFileName)
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(asset => asset.ObjectKey)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(asset => asset.ContentType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(asset => asset.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(asset => asset.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(asset => asset.ObjectKey)
                .IsUnique();

            entity.HasIndex(asset => new
            {
                asset.OwnerType,
                asset.OwnerEntityId
            });

            entity.HasIndex(asset => new
            {
                asset.UploadedByUserId,
                asset.CreatedAt
            });

            entity.HasOne(asset => asset.UploadedByUser)
                .WithMany(user => user.UploadedMediaAssets)
                .HasForeignKey(asset => asset.UploadedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for AdditionalRepairRecommendation.
        builder.Entity<AdditionalRepairRecommendation>(entity =>
        {
            entity.ToTable("additional_repair_recommendations");

            entity.HasKey(recommendation =>
                recommendation.AdditionalRepairRecommendationId
            );

            entity.Property(recommendation => recommendation.Title)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(recommendation => recommendation.MechanicNotes)
                .HasMaxLength(1000);

            entity.Property(recommendation => recommendation.CustomerDecisionNotes)
                .HasMaxLength(500);

            entity.Property(recommendation => recommendation.Status)
                .HasConversion<string>()
                .HasMaxLength(40)
                .IsRequired();

            entity.Property(recommendation => recommendation.EstimatedTotalAmount)
                .HasPrecision(10, 2);

            entity.Property(recommendation => recommendation.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(recommendation => recommendation.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(recommendation => new
            {
                recommendation.BookingId,
                recommendation.Status
            });

            entity.HasIndex(recommendation =>
                recommendation.CreatedByMechanicUserId
            );

            entity.HasOne(recommendation => recommendation.Booking)
                .WithMany(booking => booking.AdditionalRepairRecommendations)
                .HasForeignKey(recommendation => recommendation.BookingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(recommendation => recommendation.CreatedByMechanicUser)
                .WithMany(user =>
                    user.CreatedAdditionalRepairRecommendations
                )
                .HasForeignKey(recommendation =>
                    recommendation.CreatedByMechanicUserId
                )
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for AdditionalRepairRecommendationItem.
        builder.Entity<AdditionalRepairRecommendationItem>(entity =>
        {
            entity.ToTable("additional_repair_recommendation_items");

            entity.HasKey(item =>
                item.AdditionalRepairRecommendationItemId
            );

            entity.Property(item => item.ItemType)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(item => item.Description)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(item => item.Quantity)
                .HasPrecision(10, 2);

            entity.Property(item => item.UnitEstimatedPrice)
                .HasPrecision(10, 2);

            entity.Property(item => item.EstimatedLineTotal)
                .HasPrecision(10, 2);

            entity.Property(item => item.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(item =>
                item.AdditionalRepairRecommendationId
            );

            entity.HasIndex(item => item.PartId);

            entity.HasOne(item => item.Part)
                .WithMany()
                .HasForeignKey(item => item.PartId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(item => item.Recommendation)
                .WithMany(recommendation => recommendation.Items)
                .HasForeignKey(item =>
                    item.AdditionalRepairRecommendationId
                )
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for BookingRescheduleRequest.
        builder.Entity<BookingRescheduleRequest>(entity =>
        {
            entity.ToTable("booking_reschedule_requests");

            entity.HasKey(request => request.BookingRescheduleRequestId);

            entity.Property(request => request.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(request => request.CustomerReason)
                .HasMaxLength(500);

            entity.Property(request => request.AdminDecisionNotes)
                .HasMaxLength(500);

            entity.Property(request => request.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(request => request.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(request => new
            {
                request.BookingId,
                request.Status
            });

            entity.HasIndex(request => new
            {
                request.RequestedByCustomerUserId,
                request.CreatedAt
            });

            entity.HasIndex(request => request.DecidedByAdminUserId);

            entity.HasOne(request => request.Booking)
                .WithMany(booking => booking.RescheduleRequests)
                .HasForeignKey(request => request.BookingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(request => request.RequestedByCustomerUser)
                .WithMany(user => user.RequestedBookingRescheduleRequests)
                .HasForeignKey(request =>
                    request.RequestedByCustomerUserId
                )
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(request => request.DecidedByAdminUser)
                .WithMany(user => user.DecidedBookingRescheduleRequests)
                .HasForeignKey(request =>
                    request.DecidedByAdminUserId
                )
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for InAppNotification.
        builder.Entity<InAppNotification>(entity =>
        {
            entity.ToTable("in_app_notifications");

            entity.HasKey(notification => notification.InAppNotificationId);

            entity.Property(notification => notification.NotificationType)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(notification => notification.RelatedEntityType)
                .HasConversion<string>()
                .HasMaxLength(50);

            entity.Property(notification => notification.Title)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(notification => notification.Message)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(notification => notification.IsRead)
                .HasDefaultValue(false);

            entity.Property(notification => notification.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(notification => new
            {
                notification.RecipientUserId,
                notification.IsRead,
                notification.CreatedAt
            });

            entity.HasIndex(notification => new
            {
                notification.RelatedEntityType,
                notification.RelatedEntityId
            });

            entity.HasOne(notification => notification.RecipientUser)
                .WithMany(user => user.ReceivedNotifications)
                .HasForeignKey(notification => notification.RecipientUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Step: Configure the database mapping, constraints, indexes, and relationships for MaintenanceReminder.
        builder.Entity<MaintenanceReminder>(entity =>
        {
            entity.ToTable("maintenance_reminders");

            entity.HasKey(reminder => reminder.MaintenanceReminderId);

            entity.Property(reminder => reminder.Title)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(reminder => reminder.Description)
                .HasMaxLength(1000);

            entity.Property(reminder => reminder.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(reminder => reminder.CompletionNotes)
                .HasMaxLength(500);

            entity.Property(reminder => reminder.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(reminder => reminder.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(reminder => new
            {
                reminder.VehicleId,
                reminder.Status,
                reminder.DueDate
            });

            entity.HasIndex(reminder => new
            {
                reminder.VehicleId,
                reminder.Status,
                reminder.DueMileage
            });

            entity.HasIndex(reminder => new
            {
                reminder.CreatedByUserId,
                reminder.CreatedAt
            });

            entity.HasIndex(reminder => reminder.RelatedBookingId);

            entity.HasOne(reminder => reminder.Vehicle)
                .WithMany(vehicle => vehicle.MaintenanceReminders)
                .HasForeignKey(reminder => reminder.VehicleId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(reminder => reminder.CreatedByUser)
                .WithMany(user => user.CreatedMaintenanceReminders)
                .HasForeignKey(reminder => reminder.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(reminder => reminder.RelatedBooking)
                .WithMany(booking => booking.RelatedMaintenanceReminders)
                .HasForeignKey(reminder => reminder.RelatedBookingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(reminder => reminder.CompletedByUser)
                .WithMany(user => user.CompletedMaintenanceReminders)
                .HasForeignKey(reminder => reminder.CompletedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

    }
    // Purpose:
    // Normalizes tracked DateTimeOffset values before performing a synchronous database save.
    //
    // Process:
    // Applies the project-wide timestamp convention and delegates persistence to Entity Framework.
    //
    // Returns:
    // Returns the number of state entries written.
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        NormalizeDateTimeOffsetValues();

        // Step: Persist the tracked changes as the authoritative database state before reporting success.
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    // Purpose:
    // Normalizes tracked DateTimeOffset values before performing an asynchronous database save.
    //
    // Process:
    // Applies timestamp normalization, forwards cancellation, and delegates persistence to Entity Framework.
    //
    // Returns:
    // Returns a task containing the number of state entries written.
    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default
    )
    {
        NormalizeDateTimeOffsetValues();

        // Step: Persist the tracked changes as the authoritative database state before reporting success.
        return base.SaveChangesAsync(
            acceptAllChangesOnSuccess,
            cancellationToken
        );
    }

    // Purpose:
    // Ensures DateTimeOffset values tracked by Entity Framework use the storage convention expected by PostgreSQL.
    //
    // Process:
    // Walks added and modified entries, inspects DateTimeOffset properties, and converts non-null values to UTC without changing unrelated fields.
    //
    // Returns:
    // Mutates tracked values in memory before SaveChanges sends commands.
    private void NormalizeDateTimeOffsetValues()
    {
        ChangeTracker.DetectChanges();

        // Step: Process each returned item independently so one collection can be handled in a predictable sequence.
        foreach (var entry in ChangeTracker.Entries()
            .Where(entry =>
                entry.State == EntityState.Added ||
                entry.State == EntityState.Modified
            ))
        {
            // Step: Process each returned item independently so one collection can be handled in a predictable sequence.
            foreach (var property in entry.Properties)
            {
                if (property.Metadata.ClrType == typeof(DateTimeOffset) &&
                    property.CurrentValue is DateTimeOffset value)
                {
                    property.CurrentValue = value.ToUniversalTime();
                }
                else if (property.Metadata.ClrType == typeof(DateTimeOffset?) &&
                         property.CurrentValue is DateTimeOffset nullableValue)
                {
                    property.CurrentValue = nullableValue.ToUniversalTime();
                }
            }
        }
    }
}
