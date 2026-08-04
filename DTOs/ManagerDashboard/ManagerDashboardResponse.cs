namespace AutoCare.DTOs.ManagerDashboard;

// Purpose:
// Defines the public response contract for the manager dashboard and its operational summaries.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class ManagerDashboardResponse
{
    // UTC timestamp indicating when the dashboard or summary was generated.
    public DateTimeOffset GeneratedAt { get; set; }

    // Total number of bookings included in the dashboard summary.
    public int TotalBookings { get; set; }

    // Number of bookings scheduled for the current day.
    public int TodayScheduledBookings { get; set; }

    // Number of bookings waiting for confirmation or assignment.
    public int PendingBookings { get; set; }

    // Number of bookings currently active for the mechanic.
    public int ActiveBookings { get; set; }

    // Number of bookings completed by the mechanic in the measured period.
    public int CompletedBookings { get; set; }

    // Estimated revenue represented by completed bookings in the dashboard period.
    public decimal CompletedEstimatedRevenue { get; set; }

    // Grouped booking counts used to build the manager dashboard status summary.
    public List<BookingStatusCountResponse> BookingStatusSummary { get; set; }
        = new List<BookingStatusCountResponse>();

    // Per-mechanic workload information used by managers when assigning work.
    public List<MechanicWorkloadResponse> MechanicWorkloads { get; set; }
        = new List<MechanicWorkloadResponse>();

    // Recent booking summaries displayed on the manager dashboard.
    public List<RecentBookingResponse> RecentBookings { get; set; }
        = new List<RecentBookingResponse>();
}
