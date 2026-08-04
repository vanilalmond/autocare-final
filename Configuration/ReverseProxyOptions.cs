using System.Net;

namespace AutoCare.Configuration;

public sealed class ReverseProxyOptions
{
    public const string SectionName = "ReverseProxy";

    // Enable only when AutoCare is bound privately behind Nginx, an ALB, or a
    // similarly controlled proxy that sets X-Forwarded-For and X-Forwarded-Proto.
    public bool Enabled { get; init; }

    // Trust only explicit proxy addresses. Do not use 0.0.0.0 or :: here.
    public List<string> TrustedProxyAddresses { get; init; } = ["127.0.0.1", "::1"];

    public bool HasValidConfiguration()
    {
        if (!Enabled)
        {
            return true;
        }

        return TrustedProxyAddresses is { Count: > 0 } &&
               TrustedProxyAddresses.All(address =>
               {
                   if (!IPAddress.TryParse(address, out var parsedAddress))
                   {
                       return false;
                   }

                   return !IPAddress.Any.Equals(parsedAddress) &&
                          !IPAddress.IPv6Any.Equals(parsedAddress);
               });
    }
}
