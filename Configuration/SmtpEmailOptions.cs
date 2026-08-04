namespace AutoCare.Configuration;

public sealed class SmtpEmailOptions
{
    public const string SectionName = "EmailSmtp";

    public bool Enabled { get; set; }

    public string Host { get; set; } = "smtp.gmail.com";

    public int Port { get; set; } = 587;

    public bool EnableSsl { get; set; } = true;

    public string UserName { get; set; } = string.Empty;

    // For Gmail this is an App Password, never the account password.
    public string AppPassword { get; set; } = string.Empty;

    public string FromEmail { get; set; } = string.Empty;

    public string FromName { get; set; } = "AutoCare";

    public bool HasValidConfiguration()
    {
        return Enabled
            && !string.IsNullOrWhiteSpace(Host)
            && Port is > 0 and <= 65535
            && !string.IsNullOrWhiteSpace(UserName)
            && !string.IsNullOrWhiteSpace(AppPassword)
            && !string.IsNullOrWhiteSpace(FromEmail);
    }
}
