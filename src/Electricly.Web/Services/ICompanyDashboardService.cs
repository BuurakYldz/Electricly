namespace Electricly.Web.Services;

public interface ICompanyDashboardService
{
    Task<CompanyDashboardData> GetDashboardDataAsync(int companyId);
}
