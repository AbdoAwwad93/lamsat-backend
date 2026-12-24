using LamsatBeauty.Api.Models;
using LamsatBeauty.Api.Repositories;
using LamsatBeauty.Api.Services.Storage;

namespace LamsatBeauty.Api.Services;

public enum CustomerUploadFailure
{
    InvalidToken,
    NotFound,
    InvalidImage,
    Conflict
}

public sealed record CustomerUploadResult(
    CustomerUploadFailure? Failure, string? Message, Guid? ResourceId = null)
{
    public bool Succeeded => Failure is null;
}

public interface ICustomerMediaService
{
    Task<CustomerUploadResult> UploadCustomReferenceAsync(
        Guid customRequestId, string? uploadToken, IFormFile file, CancellationToken cancellationToken);
    Task<CustomerUploadResult> UploadPaymentReceiptAsync(
        string? uploadToken, IFormFile file, CancellationToken cancellationToken);
    Task<StoredObject?> GetCustomReferenceForAdminAsync(
        Guid customRequestId, Guid imageId, CancellationToken cancellationToken);
    Task<StoredObject?> GetLegacyCustomReferenceForAdminAsync(
        Guid customRequestId, CancellationToken cancellationToken);
    Task<StoredObject?> GetPaymentReceiptForAdminAsync(
        Guid orderId, CancellationToken cancellationToken);
}

public sealed class CustomerMediaService : ICustomerMediaService
{
    private const int MaxCustomRequestImages = 5;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IObjectStorage _storage;
    private readonly ICustomerUploadTokenService _uploadTokens;
    private readonly ILogger<CustomerMediaService> _logger;

    public CustomerMediaService(
        IUnitOfWork unitOfWork,
        IObjectStorage storage,
        ICustomerUploadTokenService uploadTokens,
        ILogger<CustomerMediaService> logger)
    {
        _unitOfWork = unitOfWork;
        _storage = storage;
        _uploadTokens = uploadTokens;
        _logger = logger;
    }

    public async Task<CustomerUploadResult> UploadCustomReferenceAsync(
        Guid customRequestId, string? uploadToken, IFormFile file, CancellationToken cancellationToken)
    {
        if (!_uploadTokens.TryValidate(
                uploadToken, CustomerUploadPurpose.CustomRequestReference, out var tokenRequestId) ||
            tokenRequestId != customRequestId)
            return Failure(CustomerUploadFailure.InvalidToken, "رمز رفع الصورة غير صحيح أو انتهت صلاحيته.");

        var image = await ImageFileValidator.ValidateAsync(file, cancellationToken);
        if (image.Error is not null)
            return Failure(CustomerUploadFailure.InvalidImage, image.Error);

        var request = await _unitOfWork.Admin.GetCustomRequestForCustomerUploadAsync(customRequestId);
        if (request is null)
            return Failure(CustomerUploadFailure.NotFound, "طلب التصميم مش موجود.");
        if (!AcceptsReferenceImages(request.Status))
            return Failure(CustomerUploadFailure.Conflict, "لا يمكن إضافة صور لهذا الطلب.");
        if (await _unitOfWork.Admin.GetCustomRequestImageCountAsync(customRequestId) >= MaxCustomRequestImages)
            return Failure(CustomerUploadFailure.Conflict, "وصل الطلب للحد الأقصى وهو خمس صور.");

        var objectKey = $"uploads/custom-orders/{customRequestId:N}/{Guid.NewGuid():N}{image.Extension}";
        await using (var stream = file.OpenReadStream())
            await _storage.UploadAsync(
                ObjectStorageBucket.CustomOrderImages, objectKey, stream, image.ContentType!, cancellationToken);

        CustomerUploadResult result;
        try
        {
            result = await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                if (!await _unitOfWork.Admin.LockCustomRequestForUpdateAsync(customRequestId))
                    return Failure(CustomerUploadFailure.NotFound, "طلب التصميم مش موجود.");

                var current = await _unitOfWork.Admin.GetCustomRequestAsync(customRequestId);
                if (current is null)
                    return Failure(CustomerUploadFailure.NotFound, "طلب التصميم مش موجود.");
                if (!AcceptsReferenceImages(current.Status) ||
                    await _unitOfWork.Admin.GetCustomRequestImageCountAsync(customRequestId) >=
                    MaxCustomRequestImages)
                    return Failure(CustomerUploadFailure.Conflict, "لا يمكن إضافة صور أخرى لهذا الطلب.");

                var referenceImage = new CustomRequestImage
                {
                    CustomRequestId = customRequestId,
                    PublicId = objectKey
                };
                _unitOfWork.Admin.AddCustomRequestImage(referenceImage);
                current.UpdatedAt = DateTime.UtcNow;
                await _unitOfWork.Admin.SaveChangesAsync();
                return new CustomerUploadResult(null, null, referenceImage.Id);
            });
        }
        catch
        {
            await DeleteUploadedObjectAsync(ObjectStorageBucket.CustomOrderImages, objectKey);
            throw;
        }

        if (!result.Succeeded)
            await DeleteUploadedObjectAsync(ObjectStorageBucket.CustomOrderImages, objectKey);
        return result;
    }

    public async Task<CustomerUploadResult> UploadPaymentReceiptAsync(
        string? uploadToken, IFormFile file, CancellationToken cancellationToken)
    {
        if (!_uploadTokens.TryValidate(
                uploadToken, CustomerUploadPurpose.OrderPaymentReceipt, out var orderId))
            return Failure(CustomerUploadFailure.InvalidToken, "رمز رفع الإيصال غير صحيح أو انتهت صلاحيته.");

        var image = await ImageFileValidator.ValidateAsync(file, cancellationToken);
        if (image.Error is not null)
            return Failure(CustomerUploadFailure.InvalidImage, image.Error);

        var order = await _unitOfWork.Admin.GetOrderForCustomerUploadAsync(orderId);
        if (order is null)
            return Failure(CustomerUploadFailure.NotFound, "الطلب مش موجود.");
        if (!AcceptsPaymentReceipts(order.Status))
            return Failure(CustomerUploadFailure.Conflict, "لا يمكن إضافة إيصال لهذا الطلب.");
        if (await _unitOfWork.Admin.GetPaymentReceiptAsync(orderId) is not null)
            return Failure(CustomerUploadFailure.Conflict, "تم رفع إيصال الدفع بالفعل لهذا الطلب.");

        var objectKey = $"uploads/payment-receipts/{orderId:N}/{Guid.NewGuid():N}{image.Extension}";
        await using (var stream = file.OpenReadStream())
            await _storage.UploadAsync(
                ObjectStorageBucket.PaymentReceipts, objectKey, stream, image.ContentType!, cancellationToken);

        CustomerUploadResult result;
        try
        {
            result = await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                if (!await _unitOfWork.Admin.LockOrderForUpdateAsync(orderId))
                    return Failure(CustomerUploadFailure.NotFound, "الطلب مش موجود.");

                var current = await _unitOfWork.Admin.GetOrderAsync(orderId);
                if (current is null)
                    return Failure(CustomerUploadFailure.NotFound, "الطلب مش موجود.");
                if (!AcceptsPaymentReceipts(current.Status) ||
                    await _unitOfWork.Admin.GetPaymentReceiptAsync(orderId) is not null)
                    return Failure(CustomerUploadFailure.Conflict, "تم رفع إيصال الدفع بالفعل لهذا الطلب.");

                var receipt = new PaymentReceipt
                {
                    OrderId = orderId,
                    PublicId = objectKey
                };
                _unitOfWork.Admin.AddPaymentReceipt(receipt);
                await _unitOfWork.Admin.SaveChangesAsync();
                return new CustomerUploadResult(null, null, receipt.Id);
            });
        }
        catch
        {
            await DeleteUploadedObjectAsync(ObjectStorageBucket.PaymentReceipts, objectKey);
            throw;
        }

        if (!result.Succeeded)
            await DeleteUploadedObjectAsync(ObjectStorageBucket.PaymentReceipts, objectKey);
        return result;
    }

    public async Task<StoredObject?> GetCustomReferenceForAdminAsync(
        Guid customRequestId, Guid imageId, CancellationToken cancellationToken)
    {
        var image = await _unitOfWork.Admin.GetCustomRequestImageAsync(customRequestId, imageId);
        return image is null
            ? null
            : await _storage.DownloadAsync(
                ObjectStorageBucket.CustomOrderImages, image.PublicId, cancellationToken);
    }

    public async Task<StoredObject?> GetLegacyCustomReferenceForAdminAsync(
        Guid customRequestId, CancellationToken cancellationToken)
    {
        var request = await _unitOfWork.Admin.GetCustomRequestAsync(customRequestId);
        return string.IsNullOrWhiteSpace(request?.ReferenceImagePublicId)
            ? null
            : await _storage.DownloadAsync(
                ObjectStorageBucket.CustomOrderImages, request.ReferenceImagePublicId, cancellationToken);
    }

    public async Task<StoredObject?> GetPaymentReceiptForAdminAsync(
        Guid orderId, CancellationToken cancellationToken)
    {
        var receipt = await _unitOfWork.Admin.GetPaymentReceiptAsync(orderId);
        return receipt is null
            ? null
            : await _storage.DownloadAsync(
                ObjectStorageBucket.PaymentReceipts, receipt.PublicId, cancellationToken);
    }

    private static bool AcceptsReferenceImages(CustomRequestStatus status) =>
        status is CustomRequestStatus.New or CustomRequestStatus.Contacted;

    private static bool AcceptsPaymentReceipts(OrderStatus status) =>
        status is not (OrderStatus.Cancelled or OrderStatus.Delivered);

    private static CustomerUploadResult Failure(CustomerUploadFailure failure, string message) =>
        new(failure, message);

    private async Task DeleteUploadedObjectAsync(ObjectStorageBucket bucket, string objectKey)
    {
        try
        {
            await _storage.DeleteAsync(bucket, objectKey, CancellationToken.None);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Could not remove unreferenced uploaded object {ObjectKey}.", objectKey);
        }
    }
}
