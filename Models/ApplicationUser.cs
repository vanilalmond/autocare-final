using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the application user domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class ApplicationUser : IdentityUser
{
    // Purpose:
    // Stores the full name displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    // Purpose:
    // Indicates whether is active is true for the current record or page state.
    public bool IsActive { get; set; } = true;

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Contains the vehicles displayed or processed by the current page or operation.
    public ICollection<Vehicle> Vehicles { get; set; }
        = new List<Vehicle>();

    // Purpose:
    // Stores the service bookings value used by the application user contract.
    public ICollection<ServiceBooking> ServiceBookings { get; set; }
        = new List<ServiceBooking>();

    // Purpose:
    // Stores the mechanic assignments value used by the application user contract.
    public ICollection<BookingAssignment> MechanicAssignments { get; set; }
        = new List<BookingAssignment>();

    // Purpose:
    // Stores the admin assignments value used by the application user contract.
    public ICollection<BookingAssignment> AdminAssignments { get; set; }
        = new List<BookingAssignment>();

    // Purpose:
    // Stores the mechanic progress updates value used by the application user contract.
    public ICollection<ServiceProgressUpdate> MechanicProgressUpdates { get; set; }
        = new List<ServiceProgressUpdate>();

    // Purpose:
    // Stores the issued invoices value used by the application user contract.
    public ICollection<Invoice> IssuedInvoices { get; set; }
        = new List<Invoice>();

    // Purpose:
    // Stores the service feedbacks value used by the application user contract.
    public ICollection<ServiceFeedback> ServiceFeedbacks { get; set; }
        = new List<ServiceFeedback>();

    // Purpose:
    // Stores the uploaded media assets value used by the application user contract.
    public ICollection<MediaAsset> UploadedMediaAssets { get; set; }
        = new List<MediaAsset>();

    public ICollection<AdditionalRepairRecommendation>
        CreatedAdditionalRepairRecommendations { get; set; }
        = new List<AdditionalRepairRecommendation>();

    public ICollection<BookingRescheduleRequest>
        RequestedBookingRescheduleRequests { get; set; }
        = new List<BookingRescheduleRequest>();

    public ICollection<BookingRescheduleRequest>
        DecidedBookingRescheduleRequests { get; set; }
        = new List<BookingRescheduleRequest>();

    // Purpose:
    // Stores the received notifications value used by the application user contract.
    public ICollection<InAppNotification> ReceivedNotifications { get; set; }
        = new List<InAppNotification>();

    // Purpose:
    // Stores the created maintenance reminders value used by the application user contract.
    public ICollection<MaintenanceReminder> CreatedMaintenanceReminders { get; set; }
        = new List<MaintenanceReminder>();

    // Purpose:
    // Stores the completed maintenance reminders value used by the application user contract.
    public ICollection<MaintenanceReminder> CompletedMaintenanceReminders { get; set; }
        = new List<MaintenanceReminder>();

    public ICollection<ServiceCentreMechanicAssignment>
        ServiceCentreMechanicAssignments { get; set; }
        = new List<ServiceCentreMechanicAssignment>();

    public ICollection<ServiceCentreMechanicAssignment>
        CreatedServiceCentreMechanicAssignments { get; set; }
        = new List<ServiceCentreMechanicAssignment>();

    // Purpose:
    // Stores the performed inventory transactions value used by the application user contract.
    public ICollection<InventoryTransaction> PerformedInventoryTransactions { get; set; }
        = new List<InventoryTransaction>();

    // Purpose:
    // Stores the initiated payment transactions value used by the application user contract.
    public ICollection<PaymentTransaction> InitiatedPaymentTransactions { get; set; }
        = new List<PaymentTransaction>();
}
