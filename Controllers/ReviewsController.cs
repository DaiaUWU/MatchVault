using MatchVault.Data;
using MatchVault.Models;
using MatchVault.Services;
using MatchVault.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MatchVault.Controllers;

[Authorize]
public class ReviewsController(ApplicationDbContext db, ICommunityService community, UserManager<IdentityUser> users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Edit(int matchId)
    {
        if (!await LoadMatchTitle(matchId)) return NotFound();
        return View(await community.GetReviewInputAsync(users.GetUserId(User)!, matchId));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(ReviewInput input)
    {
        if (!await LoadMatchTitle(input.MatchId)) return NotFound();
        if (!ModelState.IsValid) return View(input);
        var result = await community.SaveReviewAsync(users.GetUserId(User)!, input);
        if (result == CommunityResult.NotFound) return NotFound();
        if (result == CommunityResult.Invalid)
        {
            ModelState.AddModelError(string.Empty, "Review could not be saved. Check the score and comment, then try again.");
            return View(input);
        }
        return RedirectToAction("Details", "Matches", new { id = input.MatchId });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, int matchId)
    {
        // Do not trust a submitted matchId for access control.
        var result = await community.DeleteReviewAsync(users.GetUserId(User)!, id,
            User.IsInRole(RoleNames.Administrator));
        if (result == CommunityResult.NotFound) return NotFound();
        return RedirectToAction("Details", "Matches", new { id = matchId });
    }

    private async Task<bool> LoadMatchTitle(int matchId)
    {
        ViewBag.MatchTitle = await db.Matches.Where(m => m.Id == matchId).Select(m => m.Title).FirstOrDefaultAsync();
        return ViewBag.MatchTitle != null;
    }
}
