using AutoCare.Models.Enums;

namespace AutoCare.DTOs.ManagerDashboard;

// Purpose:
// Defines the public response contract for the number of bookings in one status group.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class BookingStatusCountResponse
{
    // Current lifecycle status of the represented record.
    public BookingStatus Status { get; set; }

    // Number of records represented by this grouped result.
    public int Count { get; set; }
}
