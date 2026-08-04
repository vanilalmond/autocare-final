using Amazon.SimpleNotificationService;

namespace AutoCare.Infrastructure;

// Type overview:
// Abstraction for creating the configured Amazon SNS client used by notification publishers.
public interface IAmazonSimpleNotificationServiceClientFactory
{
    IAmazonSimpleNotificationService CreateClient();
}
