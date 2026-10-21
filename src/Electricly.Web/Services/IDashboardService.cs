namespace Electricly.Web.Services;

public interface IDashboardService
{
    Task<DashboardData> GetDashboardDataAsync();
}
