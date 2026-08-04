namespace AutoCare.Common.Responses;

// Type overview:
// Standard successful API envelope that keeps response data, messages, and trace identifiers consistent across endpoints.
public class ApiResponse<T>
{
    // Indicates whether ccess is enabled or true for this record.
    public bool Success { get; set; }

    // Carries the message value used by this contract or workflow.
    public string Message { get; set; } = string.Empty;

    // Carries the data value used by this contract or workflow.
    public T? Data { get; set; }

    // Unique identifier used to reference the related trace  record.
    public string? TraceId { get; set; }

    // Purpose:
    // Creates the standard successful API envelope used by AutoCare controllers.
    //
    // Process:
    // Copies the response data, caller-provided message, and optional trace identifier into a consistent contract.
    //
    // Returns:
    // Returns a populated ApiResponse instance.
    public static ApiResponse<T> SuccessResponse(
        T data,
        string message = "Request completed successfully.",
        string? traceId = null
    )
    {
        return new ApiResponse<T>
        {
            Success = true,
            Message = message,
            Data = data,
            TraceId = traceId
        };
    }
}
