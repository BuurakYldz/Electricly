namespace Electricly.Web.Models;

public enum CompanyMemberRole
{
    Owner,
    Member
}

public class CompanyMember
{
    public int Id { get; set; }

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public CompanyMemberRole Role { get; set; } = CompanyMemberRole.Member;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
