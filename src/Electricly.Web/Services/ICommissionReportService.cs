namespace Electricly.Web.Services;

public interface ICommissionReportService
{
    Task<CommissionReportData> GetReportAsync();
}
