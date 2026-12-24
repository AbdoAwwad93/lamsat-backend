namespace LamsatBeauty.Api.Services.Storage;

public enum ObjectStorageBucket
{
    ProductImages,
    CustomOrderImages,
    PaymentReceipts
}

public sealed record StoredObject(byte[] Content, string? ContentType);
