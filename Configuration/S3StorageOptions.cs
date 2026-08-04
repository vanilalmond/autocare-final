using System.Text.RegularExpressions;

namespace AutoCare.Configuration;

public sealed class S3StorageOptions
{
    public const string SectionName = "S3";

    public bool Enabled { get; init; }

    public string Region { get; init; } = string.Empty;

    public string BucketName { get; init; } = string.Empty;

    public string ObjectKeyPrefix { get; init; } = "autocare-media";

    public int PresignedUploadExpirySeconds { get; init; } = 300;

    public int PresignedDownloadExpirySeconds { get; init; } = 300;

    public long MaxUploadBytes { get; init; } = 10 * 1024 * 1024;

    public List<string> AllowedContentTypes { get; init; } = new()
    {
        "image/jpeg",
        "image/png",
        "image/webp",
        "application/pdf"
    };

    public bool DeleteObjectOnSoftDelete { get; init; } = true;

    public bool HasValidConfiguration()
    {
        if (string.IsNullOrWhiteSpace(Region) ||
            Region.StartsWith("REPLACE_WITH_", StringComparison.OrdinalIgnoreCase) ||
            Region.Length > 64 ||
            Region.Any(char.IsWhiteSpace))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(BucketName) ||
            BucketName.StartsWith("REPLACE_WITH_", StringComparison.OrdinalIgnoreCase) ||
            BucketName.Length is < 3 or > 63 ||
            !Regex.IsMatch(BucketName, "^[a-z0-9][a-z0-9.-]*[a-z0-9]$"))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(ObjectKeyPrefix) ||
            ObjectKeyPrefix.StartsWith('/') ||
            ObjectKeyPrefix.EndsWith('/') ||
            ObjectKeyPrefix.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        if (PresignedUploadExpirySeconds is < 60 or > 900 ||
            PresignedDownloadExpirySeconds is < 60 or > 900 ||
            MaxUploadBytes is < 1 or > 52_428_800 ||
            AllowedContentTypes is not { Count: > 0 })
        {
            return false;
        }

        return AllowedContentTypes.All(contentType =>
            !string.IsNullOrWhiteSpace(contentType) &&
            contentType.Length <= 100
        );
    }
}
