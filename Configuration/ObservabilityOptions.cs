namespace AutoCare.Configuration;

public sealed class ObservabilityOptions
{
    public const string SectionName = "Observability";

    // Keep disabled until an ADOT/OpenTelemetry Collector is deployed.
    public bool Enabled { get; set; }

    public string ServiceName { get; set; } = "AutoCare.Cloud";

    public string ServiceNamespace { get; set; } = "AutoCare";

    // An OTLP gRPC collector endpoint, normally http://127.0.0.1:4317 on EC2
    // when ADOT runs beside the application. Never include credentials here.
    public string OtlpEndpoint { get; set; } = string.Empty;

    public double TraceSampleRatio { get; set; } = 1.0;

    public bool UseJsonConsole { get; set; }

    public bool TraceHealthCheckRequests { get; set; }

    public bool LogHealthCheckRequests { get; set; }

    public bool HasValidConfiguration()
    {
        if (string.IsNullOrWhiteSpace(ServiceName) ||
            string.IsNullOrWhiteSpace(ServiceNamespace) ||
            TraceSampleRatio < 0 || TraceSampleRatio > 1)
        {
            return false;
        }

        return !Enabled ||
               Uri.TryCreate(OtlpEndpoint, UriKind.Absolute, out var endpoint) &&
               (endpoint.Scheme == Uri.UriSchemeHttp || endpoint.Scheme == Uri.UriSchemeHttps);
    }
}
