using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;

namespace LamsatBeauty.Api.Services.Storage;

public sealed class NeonObjectStorage : IObjectStorage, IDisposable
{
    private readonly Lazy<StorageSettings> _settings;
    private readonly Lazy<IAmazonS3> _client;

    public NeonObjectStorage(IConfiguration configuration)
    {
        _settings = new Lazy<StorageSettings>(() => LoadSettings(configuration));
        _client = new Lazy<IAmazonS3>(() =>
        {
            var settings = _settings.Value;
            var clientConfig = new AmazonS3Config
            {
                ServiceURL = settings.Endpoint,
                ForcePathStyle = true,
                AuthenticationRegion = settings.Region
            };
            return new AmazonS3Client(
                new BasicAWSCredentials(settings.AccessKeyId, settings.SecretAccessKey),
                clientConfig);
        });
    }

    public string GetPublicUrl(string objectKey)
    {
        ValidateObjectKey(objectKey);
        var settings = _settings.Value;
        var escapedKey = string.Join(
            '/', objectKey.Split('/').Select(Uri.EscapeDataString));
        return $"{settings.Endpoint}/{Uri.EscapeDataString(settings.ProductImagesBucket)}/{escapedKey}";
    }

    public async Task UploadAsync(
        string objectKey, Stream content, string contentType, CancellationToken cancellationToken)
    {
        ValidateObjectKey(objectKey);
        var request = new PutObjectRequest
        {
            BucketName = _settings.Value.ProductImagesBucket,
            Key = objectKey,
            InputStream = content,
            ContentType = contentType
        };
        await _client.Value.PutObjectAsync(request, cancellationToken);
    }

    public async Task DeleteAsync(string objectKey, CancellationToken cancellationToken)
    {
        ValidateObjectKey(objectKey);
        var request = new DeleteObjectRequest
        {
            BucketName = _settings.Value.ProductImagesBucket,
            Key = objectKey
        };
        await _client.Value.DeleteObjectAsync(request, cancellationToken);
    }

    public void Dispose()
    {
        if (_client.IsValueCreated) _client.Value.Dispose();
    }

    private static StorageSettings LoadSettings(IConfiguration configuration)
    {
        var endpointValue = configuration["AWS_ENDPOINT_URL_S3"];
        var region = configuration["AWS_REGION"];
        var accessKeyId = configuration["AWS_ACCESS_KEY_ID"];
        var secretAccessKey = configuration["AWS_SECRET_ACCESS_KEY"];
        var productImagesBucket = configuration["NeonStorage:Buckets:ProductImages"];

        if (string.IsNullOrWhiteSpace(endpointValue) ||
            !Uri.TryCreate(endpointValue, UriKind.Absolute, out var endpoint) ||
            endpoint.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException(
                "AWS_ENDPOINT_URL_S3 must be a valid HTTPS Neon storage endpoint.");
        if (string.IsNullOrWhiteSpace(region) ||
            string.IsNullOrWhiteSpace(accessKeyId) ||
            string.IsNullOrWhiteSpace(secretAccessKey) ||
            string.IsNullOrWhiteSpace(productImagesBucket))
            throw new InvalidOperationException(
                "Set AWS_REGION, AWS_ACCESS_KEY_ID, AWS_SECRET_ACCESS_KEY, and NeonStorage:Buckets:ProductImages for Neon storage.");

        return new StorageSettings(
            endpoint.ToString().TrimEnd('/'), region, accessKeyId, secretAccessKey, productImagesBucket);
    }

    private static void ValidateObjectKey(string objectKey)
    {
        if (string.IsNullOrWhiteSpace(objectKey) ||
            objectKey.StartsWith('/') ||
            objectKey.Split('/').Any(segment => segment.Length == 0 || segment is "." or ".."))
            throw new ArgumentException("The object key must be a relative path.", nameof(objectKey));
    }

    private sealed record StorageSettings(
        string Endpoint, string Region, string AccessKeyId, string SecretAccessKey, string ProductImagesBucket);
}
