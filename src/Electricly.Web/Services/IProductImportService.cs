namespace Electricly.Web.Services;

public interface IProductImportService
{
    Task<ProductImportResult> ImportAsync(Stream fileStream, string fileName);
}
