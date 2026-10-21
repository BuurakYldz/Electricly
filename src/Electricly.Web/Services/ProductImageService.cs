using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Electricly.Web.Services;

public class ProductImageService(IWebHostEnvironment environment) : IProductImageService
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxFileSizeBytes = 5 * 1024 * 1024;
    private const string UploadFolder = "uploads/products";

    public async Task<string> SaveImageAsync(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            throw new InvalidOperationException("Sadece .jpg, .jpeg, .png veya .webp uzantılı görseller yüklenebilir.");
        }

        if (file.Length > MaxFileSizeBytes)
        {
            throw new InvalidOperationException("Görsel dosyası 5MB'dan büyük olamaz.");
        }

        var uploadDirectory = Path.Combine(environment.WebRootPath, UploadFolder);
        Directory.CreateDirectory(uploadDirectory);

        var fileName = $"{Guid.NewGuid()}{extension}";
        var filePath = Path.Combine(uploadDirectory, fileName);

        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        return $"/{UploadFolder}/{fileName}";
    }

    public void DeleteImage(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl) || !imageUrl.StartsWith($"/{UploadFolder}/", StringComparison.Ordinal))
        {
            return;
        }

        var filePath = Path.Combine(environment.WebRootPath, imageUrl.TrimStart('/'));
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }
    }
}
