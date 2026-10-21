namespace Electricly.Web.Services;

public interface IPayoutService
{
    Task<List<CompanyPayoutSummary>> GetAdminSummaryAsync();
    Task<CompanyPayoutStatement?> GetCompanyStatementAsync(int companyId);
    /// <summary>Ödeme kaydı oluşturur. Tutar pozitif değilse veya kalan bakiyeyi aşıyorsa hata fırlatır.</summary>
    Task RecordPayoutAsync(int companyId, decimal amount, string? note);
}
