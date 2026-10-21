namespace Electricly.Web.Models;

public class PlatformSetting
{
    public int Id { get; set; }
    public decimal DefaultCommissionRate { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
