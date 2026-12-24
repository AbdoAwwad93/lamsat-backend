using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using System.Net;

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

    public string GetPublicUrl(ObjectStorageBucket bucket, string objectKey)
    {
        if (bucket != ObjectStorageBucket.ProductImages)
            throw new InvalidOperationException("Only product images are served through public object URLs.");
        ValidateObjectKey(objectKey);
        var settings = _settings.Value;
        var escapedKey = string.Join(
            '/', objectKey.Split('/').Select(Uri.EscapeDataString));
        return $"{settings.Endpoint}/{Uri.EscapeDataString(GetBucketName(settings, bucket))}/{escapedKey}";
    }

    public async Task UploadAsync(
        ObjectStorageBucket bucket, string objectKey, Stream content, string contentType,
        CancellationToken cancellationToken)
    {
        ValidateObjectKey(objectKey);
        var request = new PutObjectRequest
        {
            BucketName = GetBucketName(_settings.Value, bucket),
            Key = objectKey,
            InputStream = content,
            ContentType = contentType
        };
        await _client.Value.PutObjectAsync(request, cancellationToken);
    }

    public async Task DeleteAsync(
        ObjectStorageBucket bucket, string objectKey, CancellationToken cancellationToken)
    {
        ValidateObjectKey(objectKey);
        var request = new DeleteObjectRequest
        {
            BucketName = GetBucketName(_settings.Value, bucket),
            Key = objectKey
        };
        await _client.Value.DeleteObjectAsync(request, cancellationToken);
    }

    public async Task<StoredObject?> DownloadAsync(
        ObjectStorageBucket bucket, string objectKey, CancellationToken cancellationToken)
    {
        ValidateObjectKey(objectKey);
        var request = new GetObjectRequest
        {
            BucketName = GetBucketName(_settings.Value, bucket),
            Key = objectKey
        };

        try
        {
            using var response = await _client.Value.GetObjectAsync(request, cancellationToken);
            await using var content = new MemoryStream();
            await response.ResponseStream.CopyToAsync(content, cancellationToken);
            return new StoredObject(content.ToArray(), response.Headers.ContentType);
        }
        catch (AmazonS3Exception exception) when (
            exception.StatusCode == HttpStatusCode.NotFound || exception.ErrorCode == "NoSuchKey")
        {
            return null;
        }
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
        if (string.IsNullOrWhiteSpace(endpointValue) ||
            !Uri.TryCreate(endpointValue, UriKind.Absolute, out var endpoint) ||
            endpoint.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException(
                "AWS_ENDPOINT_URL_S3 must be a valid HTTPS Neon storage endpoint.");
        if (string.IsNullOrWhiteSpace(region) ||
            string.IsNullOrWhiteSpace(accessKeyId) ||
            string.IsNullOrWhiteSpace(secretAccessKey))
            throw new InvalidOperationException(
                "Set AWS_REGION, AWS_ACCESS_KEY_ID, and AWS_SECRET_ACCESS_KEY for Neon storage.");

        return new StorageSettings(
            endpoint.ToString().TrimEnd('/'), region, accessKeyId, secretAccessKey,
            configuration["NeonStorage:Buckets:ProductImages"],
            configuration["NeonStorage:Buckets:CustomOrderImages"],
            configuration["NeonStorage:Buckets:PaymentReceipts"]);
    }

    private static string GetBucketName(StorageSettings settings, ObjectStorageBucket bucket)
    {
        var (value, settingName) = bucket switch
        {
            ObjectStorageBucket.ProductImages =>
                (settings.ProductImagesBucket, "NeonStorage:Buckets:ProductImages"),
            ObjectStorageBucket.CustomOrderImages =>
                (settings.CustomOrderImagesBucket, "NeonStorage:Buckets:CustomOrderImages"),
            ObjectStorageBucket.PaymentReceipts =>
                (settings.PaymentReceiptsBucket, "NeonStorage:Buckets:PaymentReceipts"),
            _ => throw new ArgumentOutOfRangeException(nameof(bucket))
        };

        return string.IsNullOrWhiteSpace(value)
            ? throw new InvalidOperationException($"Set {settingName} for Neon storage.")
            : value;
    }

    private static void ValidateObjectKey(string objectKey)
    {
        if (string.IsNullOrWhiteSpace(objectKey) ||
            objectKey.StartsWith('/') ||
            objectKey.Split('/').Any(segment => segment.Length == 0 || segment is "." or ".."))
            throw new ArgumentException("The object key must be a relative path.", nameof(objectKey));
    }

    private sealed record StorageSettings(
        string Endpoint,
        string Region,
        string AccessKeyId,
        string SecretAccessKey,
        string? ProductImagesBucket,
        string? CustomOrderImagesBucket,
        string? PaymentReceiptsBucket);
}
