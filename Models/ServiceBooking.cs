using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the service booking domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class ServiceBooking
{
    // Purpose:
    // Stores the unique identifier for the related booking record.
    [Key]
    public Guid BookingId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the booking reference value used by the service booking contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(40)]
    public string BookingReference { get; set; } = string.Empty;

    // Purpose:
    // Stores the unique identifier for the related customer user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string CustomerUserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the customer user value used by the service booking contract.
    public ApplicationUser CustomerUser { get; set; } = null!;

    // Purpose:
    // Stores the unique identifier for the related vehicle record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid VehicleId { get; set; }

    // Purpose:
    // Stores the vehicle value used by the service booking contract.
    public Vehicle Vehicle { get; set; } = null!;

    // Nullable temporarily so existing bookings remain valid after migration.
    // The booking API will require an active service centre for new bookings.
    // Purpose:
    // Stores the unique identifier for the related service centre record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public Guid? ServiceCentreId { get; set; }

    // Purpose:
    // Stores the service centre value used by the service booking contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public ServiceCentre? ServiceCentre { get; set; }

    // Purpose:
    // Stores the requested appointment at timestamp or date used to track this workflow.
    public DateTimeOffset RequestedAppointmentAt { get; set; }

    // Purpose:
    // Stores the scheduled appointment at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? ScheduledAppointmentAt { get; set; }

    // Purpose:
    // Stores the current status value that controls available workflow actions.
    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    // Purpose:
    // Stores the customer notes value used by the service booking contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(1000)]
    public string? CustomerNotes { get; set; }

    // Purpose:
    // Stores the admin notes value used by the service booking contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(1000)]
    public string? AdminNotes { get; set; }

    // Purpose:
    // Stores the cancellation reason displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(500)]
    public string? CancellationReason { get; set; }

    // Purpose:
    // Stores the cancelled at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? CancelledAt { get; set; }

    // Purpose:
    // Stores the rejection reason displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(500)]
    public string? RejectionReason { get; set; }

    // Purpose:
    // Stores the rejected at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? RejectedAt { get; set; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the booking service items value used by the service booking contract.
    public ICollection<BookingServiceItem> BookingServiceItems { get; set; }
        = new List<BookingServiceItem>();

    // Purpose:
    // Stores the assignment value used by the service booking contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public BookingAssignment? Assignment { get; set; }

    // Purpose:
    // Stores the progress updates value used by the service booking contract.
    public ICollection<ServiceProgressUpdate> ProgressUpdates { get; set; }
        = new List<ServiceProgressUpdate>();

    // Purpose:
    // Stores the invoice value used by the service booking contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public Invoice? Invoice { get; set; }

    // Purpose:
    // Stores the feedback value used by the service booking contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public ServiceFeedback? Feedback { get; set; }

    public ICollection<AdditionalRepairRecommendation>
        AdditionalRepairRecommendations { get; set; }
        = new List<AdditionalRepairRecommendation>();

    public ICollection<BookingRescheduleRequest>
        RescheduleRequests { get; set; }
        = new List<BookingRescheduleRequest>();

    // Purpose:
    // Stores the odometer reading at service value used by the service booking contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public int? OdometerReadingAtService { get; set; }

    // Purpose:
    // Stores the related maintenance reminders value used by the service booking contract.
    public ICollection<MaintenanceReminder> RelatedMaintenanceReminders { get; set; }
        = new List<MaintenanceReminder>();

    // Purpose:
    // Stores the inventory transactions value used by the service booking contract.
    public ICollection<InventoryTransaction> InventoryTransactions { get; set; }
        = new List<InventoryTransaction>();
}
