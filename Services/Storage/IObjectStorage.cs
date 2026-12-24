namespace LamsatBeauty.Api.Services.Storage;

public interface IObjectStorage
{
    string GetPublicUrl(string objectKey);
    Task UploadAsync(
        string objectKey, Stream content, string contentType, CancellationToken cancellationToken);
    Task DeleteAsync(string objectKey, CancellationToken cancellationToken);
}
