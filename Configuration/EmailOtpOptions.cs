namespace AutoCare.Configuration;

public sealed class EmailOtpOptions
{
    public const string SectionName = "EmailOtp";

    public int CodeLength { get; set; } = 6;

    public int ExpiryMinutes { get; set; } = 10;

    public int MaxVerificationAttempts { get; set; } = 5;

    public int MaxSendsPerHour { get; set; } = 3;

    // Configure outside source control. Use a random value with at least
    // 32 characters; this key is used only to HMAC one-time codes at rest.
    public string HashKey { get; set; } = string.Empty;

    public bool HasValidConfiguration()
    {
        return CodeLength == 6
            && ExpiryMinutes is >= 5 and <= 30
            && MaxVerificationAttempts is >= 3 and <= 10
            && MaxSendsPerHour is >= 1 and <= 10
            && !string.IsNullOrWhiteSpace(HashKey)
            && HashKey.Trim().Length >= 32;
    }
}
