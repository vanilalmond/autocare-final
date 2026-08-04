namespace AutoCare.Configuration;

public sealed class SnsNotificationOptions
{
    public const string SectionName = "Sns";

    // Keep false until the AWS SNS topic and least-privilege IAM role exist.
    public bool Enabled { get; set; }

    // These values must be supplied through User Secrets or deployment
    // environment variables, never committed with a real account value.
    public string Region { get; set; } = string.Empty;

    public string TopicArn { get; set; } = string.Empty;

    public string SubjectPrefix { get; set; } = "AutoCare";

    public bool HasValidConfiguration()
    {
        return !Enabled ||
               (!string.IsNullOrWhiteSpace(Region) &&
                !string.IsNullOrWhiteSpace(TopicArn) &&
                !string.IsNullOrWhiteSpace(SubjectPrefix));
    }
}
