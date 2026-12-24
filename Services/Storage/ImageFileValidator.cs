namespace LamsatBeauty.Api.Services.Storage;

public static class ImageFileValidator
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxBytes = 5 * 1024 * 1024;

    public static async Task<(string? Extension, string? ContentType, string? Error)> ValidateAsync(
        IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length == 0) return (null, null, "الملف فاضي.");
        if (file.Length > MaxBytes) return (null, null, "الصورة أكبر من ٥ ميجا.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return (null, null, "الصيغ المسموحة JPG وPNG وWebP بس.");

        if (!await HasValidImageSignatureAsync(file, extension, cancellationToken))
            return (null, null, "الملف ده مش صورة صحيحة.");

        return (extension, GetContentType(extension), null);
    }

    private static string GetContentType(string extension) => extension switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => throw new ArgumentOutOfRangeException(nameof(extension))
    };

    private static async Task<bool> HasValidImageSignatureAsync(
        IFormFile file, string extension, CancellationToken cancellationToken)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(0, 12), cancellationToken);
        if (read < 4) return false;
        return extension switch
        {
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8,
            ".png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".webp" => read >= 12 && header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                       && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P',
            _ => false
        };
    }
}
