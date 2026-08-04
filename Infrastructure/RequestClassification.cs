namespace AutoCare.Infrastructure;

// Type overview:
// Shared helper that determines whether a request should receive API-style error handling rather than an HTML error page.
public static class RequestClassification
{
    // Purpose:
    // Determines whether a request expects an API-style response.
    //
    // Process:
    // Checks the original/current path and accepted content types so exception handling can choose JSON rather than HTML.
    //
    // Returns:
    // Returns true for API requests and false for normal browser pages.
    public static bool IsApiRequest(
        HttpContext context,
        string? originalPath = null
    )
    {
        var path = originalPath ??
                   context.Request.Path.Value ??
                   string.Empty;

        if (path.StartsWith(
            "/api",
            StringComparison.OrdinalIgnoreCase
        ))
        {
            return true;
        }

        var acceptHeader = context.Request.Headers.Accept.ToString();

        return acceptHeader.Contains(
            "application/json",
            StringComparison.OrdinalIgnoreCase
        );
    }
}
