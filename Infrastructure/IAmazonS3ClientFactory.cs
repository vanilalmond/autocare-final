using Amazon.S3;

namespace AutoCare.Infrastructure;

// Type overview:
// Abstraction for obtaining a configured Amazon S3 client without coupling consumers to construction details.
public interface IAmazonS3ClientFactory
{
    IAmazonS3 CreateClient();
}
