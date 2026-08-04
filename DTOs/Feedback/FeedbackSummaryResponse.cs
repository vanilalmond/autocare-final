namespace AutoCare.DTOs.Feedback;

// Purpose:
// Defines the public response contract for aggregated customer-feedback statistics.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class FeedbackSummaryResponse
{
    // Total number of feedback records included in the summary.
    public int TotalFeedbackCount { get; set; }

    // Arithmetic mean of the feedback ratings included in the summary.
    public decimal AverageRating { get; set; }

    // Counts grouped by rating value for displaying feedback distribution.
    public List<RatingCountResponse> RatingDistribution { get; set; }
        = new List<RatingCountResponse>();

    // Most recent customer feedback items included in the summary.
    public List<FeedbackResponse> RecentFeedback { get; set; }
        = new List<FeedbackResponse>();
}
