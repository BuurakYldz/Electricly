using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Areas.Seller.Controllers;

public class TeamController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    : SellerAreaControllerBase(context, userManager)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;

    public async Task<IActionResult> Index()
    {
        var (membership, redirect) = await RequireMembershipAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        var members = await Context.CompanyMembers.AsNoTracking().Include(m => m.User)
            .Where(m => m.CompanyId == membership!.CompanyId)
            .OrderBy(m => m.Role).ThenBy(m => m.CreatedAt)
            .ToListAsync();

        ViewBag.IsOwner = membership!.Role == CompanyMemberRole.Owner;
        return View(members);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(string email)
    {
        var (membership, redirect) = await RequireMembershipAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        if (membership!.Role != CompanyMemberRole.Owner)
        {
            TempData["Error"] = "Yalnızca firma sahibi ekip üyesi ekleyebilir.";
            return RedirectToAction(nameof(Index));
        }

        var user = string.IsNullOrWhiteSpace(email) ? null : await _userManager.FindByEmailAsync(email.Trim());
        if (user is null)
        {
            TempData["Error"] = "Bu e-postayla kayıtlı bir kullanıcı bulunamadı. Kullanıcının önce siteye üye olması gerekir.";
            return RedirectToAction(nameof(Index));
        }

        if (await Context.CompanyMembers.AnyAsync(m => m.UserId == user.Id))
        {
            TempData["Error"] = "Bu kullanıcı zaten bir firmaya bağlı.";
            return RedirectToAction(nameof(Index));
        }

        Context.CompanyMembers.Add(new CompanyMember
        {
            CompanyId = membership.CompanyId,
            UserId = user.Id,
            Role = CompanyMemberRole.Member
        });
        await Context.SaveChangesAsync();

        if (!await _userManager.IsInRoleAsync(user, "Company"))
        {
            await _userManager.AddToRoleAsync(user, "Company");
        }

        TempData["Message"] = $"{user.Email} ekibe eklendi. Kullanıcı bir sonraki girişinde firma paneline erişebilecek.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id)
    {
        var (membership, redirect) = await RequireMembershipAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        if (membership!.Role != CompanyMemberRole.Owner)
        {
            TempData["Error"] = "Yalnızca firma sahibi ekip üyesi çıkarabilir.";
            return RedirectToAction(nameof(Index));
        }

        var member = await Context.CompanyMembers.Include(m => m.User)
            .FirstOrDefaultAsync(m => m.Id == id && m.CompanyId == membership.CompanyId);
        if (member is null)
        {
            return NotFound();
        }

        if (member.Role == CompanyMemberRole.Owner)
        {
            TempData["Error"] = "Firma sahibi ekipten çıkarılamaz.";
            return RedirectToAction(nameof(Index));
        }

        Context.CompanyMembers.Remove(member);
        await Context.SaveChangesAsync();
        await _userManager.RemoveFromRoleAsync(member.User, "Company");
        // Rol değişikliğinin mevcut oturumuna da yansıması için güvenlik damgasını yenile
        await _userManager.UpdateSecurityStampAsync(member.User);

        TempData["Message"] = $"{member.User.Email} ekipten çıkarıldı.";
        return RedirectToAction(nameof(Index));
    }
}
