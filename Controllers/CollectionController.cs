using MatchVault.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MatchVault.Controllers;

[Authorize]
public class CollectionController(ICommunityService community, UserManager<IdentityUser> users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await community.GetFavoritesAsync(users.GetUserId(User)!));

    [HttpPost]
    public async Task<IActionResult> Add(int matchId)
    {
        var result = await community.AddFavoriteAsync(users.GetUserId(User)!, matchId);
        if (result == CommunityResult.NotFound) return NotFound();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int matchId)
    {
        await community.RemoveFavoriteAsync(users.GetUserId(User)!, matchId);
        return RedirectToAction(nameof(Index));
    }
}
