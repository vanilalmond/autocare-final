using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace AutoCare.Observability;

// Type overview:
// Central OpenTelemetry instruments for application activities, HTTP duration, and request-count metrics.
public static class AutoCareTelemetry
{
    // Shared activity source name constant used by this component.
    public const string ActivitySourceName = "AutoCare.Cloud";
    // Shared meter name constant used by this component.
    public const string MeterName = "AutoCare.Cloud";

    private static readonly ActivitySource ActivitySource = new(ActivitySourceName);
    private static readonly Meter Meter = new(MeterName);

    private static readonly Counter<long> HttpRequestCounter =
        Meter.CreateCounter<long>(
            "autocare.http.server.requests",
            unit: "{request}",
            description: "Completed AutoCare HTTP requests."
        );

    private static readonly Histogram<double> HttpRequestDuration =
        Meter.CreateHistogram<double>(
            "autocare.http.server.duration",
            unit: "ms",
            description: "Duration of completed AutoCare HTTP requests."
        );

    private static readonly Counter<long> RequestFailureCounter =
        Meter.CreateCounter<long>(
            "autocare.http.server.failures",
            unit: "{failure}",
            description: "AutoCare HTTP requests that completed with a 5xx status."
        );

    // Purpose:
    // Starts a named application activity for distributed tracing when an observer is listening.
    //
    // Process:
    // Delegates to the shared ActivitySource so parent trace context is propagated automatically.
    //
    // Returns:
    // Returns an Activity or null when tracing is not sampled.
    public static Activity? StartOperation(string operationName) =>
        ActivitySource.StartActivity(operationName, ActivityKind.Internal);

    // Purpose:
    // Records one completed HTTP request in AutoCare metrics.
    //
    // Process:
    // Adds method, route, and status dimensions, increments the request counter, and records elapsed milliseconds in the duration histogram.
    //
    // Returns:
    // Returns no value.
    public static void RecordHttpRequest(
        string method,
        string route,
        int statusCode,
        double durationMilliseconds
    )
    {
        var tags = new TagList
        {
            { "http.request.method", method },
            { "http.route", route },
            { "http.response.status_code", statusCode }
        };

        HttpRequestCounter.Add(1, tags);
        HttpRequestDuration.Record(durationMilliseconds, tags);

        if (statusCode >= 500)
        {
            RequestFailureCounter.Add(1, tags);
        }
    }
}
