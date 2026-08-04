namespace AutoCare.Configuration;

public sealed class SqsNotificationOptions
{
    public const string SectionName = "Sqs";

    // Remains false until the SQS queue and its IAM permissions are configured.
    public bool Enabled { get; set; }

    public string Region { get; set; } = string.Empty;

    // Queue URL, not an ARN. Keep it in User Secrets or deployment settings.
    public string QueueUrl { get; set; } = string.Empty;

    // Optional defence-in-depth check for the SNS topic that is allowed to place
    // messages on this queue. The SQS resource policy remains the primary control.
    public string ExpectedSnsTopicArn { get; set; } = string.Empty;

    public int MaxNumberOfMessages { get; set; } = 5;

    public int WaitTimeSeconds { get; set; } = 10;

    public int VisibilityTimeoutSeconds { get; set; } = 60;

    public int FailureDelaySeconds { get; set; } = 15;

    public bool HasValidConfiguration()
    {
        if (!Enabled)
        {
            return true;
        }

        return !string.IsNullOrWhiteSpace(Region) &&
               !string.IsNullOrWhiteSpace(QueueUrl) &&
               Uri.TryCreate(QueueUrl, UriKind.Absolute, out _) &&
               MaxNumberOfMessages is >= 1 and <= 10 &&
               WaitTimeSeconds is >= 0 and <= 20 &&
               VisibilityTimeoutSeconds is >= 1 and <= 43_200 &&
               FailureDelaySeconds is >= 1 and <= 300;
    }
}
