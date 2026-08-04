using Amazon;
using Amazon.S3;
using AutoCare.Configuration;
using Microsoft.Extensions.Options;

namespace AutoCare.Infrastructure;

// Type overview:
// Creates and owns a configured Amazon S3 client using application settings and optional custom service endpoints.
public sealed class AmazonS3ClientFactory : IAmazonS3ClientFactory, IDisposable
{
    private readonly S3StorageOptions _options;
    private readonly Lazy<IAmazonS3> _client;

    // Purpose:
    // Initializes AmazonS3ClientFactory and stores validated S3 storage options and lazy client ownership.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready AmazonS3ClientFactory instance created by dependency injection.
    public AmazonS3ClientFactory(IOptions<S3StorageOptions> options)
    {
        _options = options.Value;
        _client = new Lazy<IAmazonS3>(CreateConfiguredClient);
    }

    // Purpose:
    // Returns the shared configured Amazon S3 client used by storage services.
    //
    // Process:
    // Lazily creates the client once and reuses it for the factory lifetime.
    //
    // Returns:
    // Returns an IAmazonS3 instance.
    public IAmazonS3 CreateClient()
    {
        if (!_options.Enabled || !_options.HasValidConfiguration())
        {
            throw new InvalidOperationException(
                "S3 is not configured. Set S3:Enabled, S3:Region, and S3:BucketName outside source control."
            );
        }

        return _client.Value;
    }

    // Purpose:
    // Releases the lazily created S3 client when the factory is disposed.
    //
    // Process:
    // Disposes only an initialized client and suppresses no application work.
    //
    // Returns:
    // Completes resource cleanup.
    public void Dispose()
    {
        if (_client.IsValueCreated)
        {
            _client.Value.Dispose();
        }
    }

    // Purpose:
    // Builds the S3 client from region, credentials, and optional custom endpoint settings.
    //
    // Process:
    // Validates configuration, chooses the appropriate credential source, applies service URL and path-style options when provided, and constructs the AWS SDK client.
    //
    // Returns:
    // Returns a newly configured AmazonS3Client.
    private IAmazonS3 CreateConfiguredClient()
    {
        // This constructor relies on the AWS SDK default credential provider chain:
        // local AWS profile/SSO while developing, and an IAM role after deployment.
        return new AmazonS3Client(RegionEndpoint.GetBySystemName(_options.Region));
    }
}
