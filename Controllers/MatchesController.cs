using MatchVault.Services;
using Microsoft.AspNetCore.Authorization;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MatchVault.Data;
using MatchVault.Models;

namespace MatchVault.Controllers
{
    public class MatchesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IMatchCatalogService _catalog;
        private readonly ICommunityService _community;

        public MatchesController(ApplicationDbContext context, IMatchCatalogService catalog, ICommunityService community)
        {
            _context = context;
            _catalog = catalog;
            _community = community;
        }

        public async Task<IActionResult> Index(string? search, string? promotion, string? sort, int page = 1)
        {
            return View(await _catalog.SearchAsync(search, promotion, sort, page));
        }

        // GET: /Matches/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var match = await _context.Matches
                .Include(m => m.WrestlingEvent)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (match == null)
                return NotFound();

            ViewBag.Reviews = await _community.GetReviewsAsync(match.Id);
            return View(match);
        }

        // GET: /Matches/Create
        [Authorize(Roles = RoleNames.Administrator)]
        public async Task<IActionResult> Create(int? eventId)
        {
            await LoadEvents(eventId);

            var match = new Match
            {
                MatchDate = DateTime.Today
            };

            if (eventId.HasValue)
            {
                var wrestlingEvent = await _context.Events
                    .FindAsync(eventId.Value);

                if (wrestlingEvent != null)
                {
                    match.EventId = wrestlingEvent.Id;
                    match.Event = wrestlingEvent.Name;
                    match.Promotion = wrestlingEvent.Promotion;
                    match.MatchDate = wrestlingEvent.EventDate;
                }
            }

            return View(match);
        }

        // POST: /Matches/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleNames.Administrator)]
        public async Task<IActionResult> Create([Bind("Title,Wrestler1,Wrestler2,Promotion,Event,MatchDate,Description,ImageUrl,EventId,MatchType,Winner,DurationMinutes,Rating")] Match match)
        {
            ModelState.Remove(nameof(Match.WrestlingEvent));

            await ApplySelectedEvent(match);

            if (!ModelState.IsValid)
            {
                await LoadEvents(match.EventId);
                return View(match);
            }

            _context.Matches.Add(match);
            await _context.SaveChangesAsync();

            if (match.EventId.HasValue)
            {
                return RedirectToAction(
                    "Details",
                    "Events",
                    new { id = match.EventId.Value });
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: /Matches/Edit/5
        [Authorize(Roles = RoleNames.Administrator)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var match = await _context.Matches.FindAsync(id);

            if (match == null)
                return NotFound();

            await LoadEvents(match.EventId);

            return View(match);
        }

        // POST: /Matches/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleNames.Administrator)]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Wrestler1,Wrestler2,Promotion,Event,MatchDate,Description,ImageUrl,EventId,MatchType,Winner,DurationMinutes,Rating")] Match match)
        {
            if (id != match.Id)
                return NotFound();

            var existingMatch = await _context.Matches
                .FirstOrDefaultAsync(m => m.Id == id);

            if (existingMatch == null)
                return NotFound();

            ModelState.Remove(nameof(Match.WrestlingEvent));

            await ApplySelectedEvent(match);

            if (!ModelState.IsValid)
            {
                await LoadEvents(match.EventId);
                return View(match);
            }

            existingMatch.Title = match.Title;
            existingMatch.Wrestler1 = match.Wrestler1;
            existingMatch.Wrestler2 = match.Wrestler2;
            existingMatch.Promotion = match.Promotion;
            existingMatch.Event = match.Event;
            existingMatch.MatchDate = match.MatchDate;
            existingMatch.Description = match.Description;
            existingMatch.ImageUrl = match.ImageUrl;
            existingMatch.EventId = match.EventId;
            existingMatch.MatchType = match.MatchType;
            existingMatch.Winner = match.Winner;
            existingMatch.DurationMinutes = match.DurationMinutes;
            existingMatch.Rating = match.Rating;

            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(Details),
                new { id = match.Id });
        }

        // GET: /Matches/Delete/5
        [Authorize(Roles = RoleNames.Administrator)]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var match = await _context.Matches
                .Include(m => m.WrestlingEvent)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (match == null)
                return NotFound();

            return View(match);
        }

        // POST: /Matches/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleNames.Administrator)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var match = await _context.Matches.FindAsync(id);

            if (match == null)
                return NotFound();

            _context.Matches.Remove(match);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // Apply event information
        private async Task ApplySelectedEvent(Match match)
        {
            if (!match.EventId.HasValue)
                return;

            var wrestlingEvent = await _context.Events
                .FindAsync(match.EventId.Value);

            if (wrestlingEvent == null)
            {
                ModelState.AddModelError(
                    nameof(Match.EventId),
                    "Selected event does not exist.");

                return;
            }

            match.Event = wrestlingEvent.Name;
            match.Promotion = wrestlingEvent.Promotion;
            match.MatchDate = wrestlingEvent.EventDate;

            ModelState.Remove(nameof(Match.Event));
            ModelState.Remove(nameof(Match.Promotion));
            ModelState.Remove(nameof(Match.MatchDate));
        }

        // Load event dropdown
        private async Task LoadEvents(int? selectedId = null)
        {
            var events = await _context.Events
                .OrderByDescending(e => e.EventDate)
                .ToListAsync();

            ViewBag.EventMetadata = events;
            ViewBag.Events = new SelectList(
                events,
                "Id",
                "Name",
                selectedId);
        }
    }
}
