using Microsoft.AspNetCore.Identity;

namespace Electricly.Web.Models;

public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    public Company? OwnedCompany { get; set; }
}
