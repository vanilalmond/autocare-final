using Amazon;
using Amazon.SQS;
using AutoCare.Configuration;
using Microsoft.Extensions.Options;

namespace AutoCare.Infrastructure;

// Type overview:
// Creates an Amazon SQS client from worker configuration for receiving and deleting queue messages.
public sealed class AmazonSqsClientFactory : IAmazonSqsClientFactory
{
    private readonly IOptions<SqsNotificationOptions> _options;

    // Purpose:
    // Initializes AmazonSqsClientFactory and stores SQS worker options used for region and service endpoint.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready AmazonSqsClientFactory instance created by dependency injection.
    public AmazonSqsClientFactory(IOptions<SqsNotificationOptions> options)
    {
        _options = options;
    }

    // Purpose:
    // Creates an Amazon SQS client using the worker region and optional custom service URL.
    //
    // Process:
    // Builds the SDK configuration and relies on the environment or instance role for credentials.
    //
    // Returns:
    // Returns an IAmazonSQS client.
    public IAmazonSQS CreateClient()
    {
        var options = _options.Value;

        // Step: Respect the feature toggle so this optional infrastructure component can be disabled safely.
        if (!options.Enabled || !options.HasValidConfiguration())
        {
            throw new InvalidOperationException(
                "SQS is disabled or its Region/QueueUrl configuration is invalid."
            );
        }

        return new AmazonSQSClient(new AmazonSQSConfig
        {
            RegionEndpoint = RegionEndpoint.GetBySystemName(options.Region)
        });
    }
}
