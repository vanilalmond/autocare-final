namespace AutoCare.DTOs.Feedback;

// Purpose:
// Defines the public response contract for the number of feedback records for one rating value.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class RatingCountResponse
{
    // Customer rating value for the completed service.
    public int Rating { get; set; }

    // Number of records represented by this grouped result.
    public int Count { get; set; }
}
