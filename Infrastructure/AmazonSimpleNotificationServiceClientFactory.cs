using Amazon;
using Amazon.SimpleNotificationService;
using AutoCare.Configuration;
using Microsoft.Extensions.Options;

namespace AutoCare.Infrastructure;

// Type overview:
// Creates an Amazon SNS client from notification configuration for cloud-event publication.
public sealed class AmazonSimpleNotificationServiceClientFactory
    : IAmazonSimpleNotificationServiceClientFactory
{
    private readonly IOptions<SnsNotificationOptions> _options;

    // Purpose:
    // Initializes AmazonSimpleNotificationServiceClientFactory and stores SNS notification options used for region and credentials.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready AmazonSimpleNotificationServiceClientFactory instance created by dependency injection.
    public AmazonSimpleNotificationServiceClientFactory(
        IOptions<SnsNotificationOptions> options
    )
    {
        _options = options;
    }

    // Purpose:
    // Creates an Amazon SNS client using configured region and optional explicit credentials.
    //
    // Process:
    // Builds the SDK configuration and chooses default credential resolution unless access keys are supplied.
    //
    // Returns:
    // Returns an IAmazonSimpleNotificationService client.
    public IAmazonSimpleNotificationService CreateClient()
    {
        var options = _options.Value;

        // Step: Respect the feature toggle so this optional infrastructure component can be disabled safely.
        if (!options.Enabled || !options.HasValidConfiguration())
        {
            throw new InvalidOperationException(
                "SNS is disabled or missing a Region/TopicArn configuration."
            );
        }

        return new AmazonSimpleNotificationServiceClient(
            new AmazonSimpleNotificationServiceConfig
            {
                RegionEndpoint = RegionEndpoint.GetBySystemName(
                    options.Region
                )
            }
        );
    }
}
