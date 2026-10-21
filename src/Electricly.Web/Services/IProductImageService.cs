using Microsoft.AspNetCore.Http;

namespace Electricly.Web.Services;

public interface IProductImageService
{
    Task<string> SaveImageAsync(IFormFile file);
    void DeleteImage(string? imageUrl);
}
