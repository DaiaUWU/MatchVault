using MatchVault.Data;
using MatchVault.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MatchVault.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = RoleNames.Administrator)]
public class DashboardController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Matches = await db.Matches.CountAsync();
        ViewBag.Events = await db.Events.CountAsync();
        ViewBag.Wrestlers = await db.Wrestlers.CountAsync();
        ViewBag.Users = await db.Users.CountAsync();
        return View(await db.Reviews.AsNoTracking().Include(r => r.User)
            .Include(r => r.Match).OrderByDescending(r => r.UpdatedAt).Take(20).ToListAsync());
    }
}
