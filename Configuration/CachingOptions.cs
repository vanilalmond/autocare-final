namespace AutoCare.Configuration;

public sealed class CachingOptions
{
    public const string SectionName = "Caching";

    public bool Enabled { get; set; } = true;

    // Supported values: Memory or Redis. Redis is for a future ElastiCache setup.
    public string Provider { get; set; } = "Memory";

    // Keep this empty in source control. Set it only through User Secrets or
    // deployment environment variables when Redis/ElastiCache is introduced.
    public string? RedisConfiguration { get; set; }

    public string InstanceName { get; set; } = "AutoCare:";

    public int ServiceCatalogueExpirySeconds { get; set; } = 300;

    public int ServiceCentreExpirySeconds { get; set; } = 300;

    public bool UsesRedis => string.Equals(
        Provider,
        "Redis",
        StringComparison.OrdinalIgnoreCase
    );

    public bool UsesMemory => string.Equals(
        Provider,
        "Memory",
        StringComparison.OrdinalIgnoreCase
    );

    public bool HasValidConfiguration()
    {
        if (!Enabled)
        {
            return true;
        }

        if (!UsesMemory && !UsesRedis)
        {
            return false;
        }

        if (UsesRedis && string.IsNullOrWhiteSpace(RedisConfiguration))
        {
            return false;
        }

        return ServiceCatalogueExpirySeconds is >= 30 and <= 3600 &&
               ServiceCentreExpirySeconds is >= 30 and <= 3600 &&
               !string.IsNullOrWhiteSpace(InstanceName);
    }
}
