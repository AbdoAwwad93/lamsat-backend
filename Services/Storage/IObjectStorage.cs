namespace LamsatBeauty.Api.Services.Storage;

public interface IObjectStorage
{
    string GetPublicUrl(ObjectStorageBucket bucket, string objectKey);
    Task UploadAsync(
        ObjectStorageBucket bucket, string objectKey, Stream content, string contentType,
        CancellationToken cancellationToken);
    Task DeleteAsync(
        ObjectStorageBucket bucket, string objectKey, CancellationToken cancellationToken);
    Task<StoredObject?> DownloadAsync(
        ObjectStorageBucket bucket, string objectKey, CancellationToken cancellationToken);
}
