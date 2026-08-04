namespace AutoCare.Common.Responses;

// Type overview:
// Standard error payload returned by AutoCare APIs, including a stable code, user-safe message, optional validation details, and trace ID.
public class ApiErrorResponse
{
    // Indicates whether ccess is enabled or true for this record.
    public bool Success { get; set; } = false;

    // Six-digit email verification code submitted for the current OTP challenge.
    public string Code { get; set; } = string.Empty;

    // Carries the message value used by this contract or workflow.
    public string Message { get; set; } = string.Empty;

    // Unique identifier used to reference the related trace  record.
    public string? TraceId { get; set; }

    // Carries the errors value used by this contract or workflow.
    public Dictionary<string, string[]>? Errors { get; set; }
}
