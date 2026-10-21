namespace Electricly.Web.Models;

public enum RefundRequestType
{
    /// <summary>Kargoya verilmeden önce müşteri iptali — onay gerektirmez.</summary>
    Cancellation,
    /// <summary>Teslimat sonrası cayma hakkı kapsamında iade — satıcı onayı gerektirir.</summary>
    Return
}

public enum RefundRequestStatus
{
    Pending,
    Approved,
    Rejected
}

public class RefundRequest
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public RefundRequestType Type { get; set; }
    public RefundRequestStatus Status { get; set; } = RefundRequestStatus.Pending;

    public string Reason { get; set; } = string.Empty;
    public string? ResolutionNote { get; set; }
    public decimal RefundedAmount { get; set; }

    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
}
