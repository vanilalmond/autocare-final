using Amazon.SQS;

namespace AutoCare.Infrastructure;

// Type overview:
// Abstraction for creating the configured Amazon SQS client used by background workers.
public interface IAmazonSqsClientFactory
{
    IAmazonSQS CreateClient();
}
