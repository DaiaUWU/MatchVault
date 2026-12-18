
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MatchVault.Data;
using MatchVault.Models;

namespace MatchVault.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.TotalMatches = await _context.Matches.CountAsync();
            ViewBag.TotalWrestlers = await _context.Wrestlers.CountAsync();
            ViewBag.TotalEvents = await _context.Events.CountAsync();

            return View();
        }

        [IgnoreAntiforgeryToken]
        public IActionResult Status(int code)
        {
            Response.StatusCode = code is >= 400 and <= 599 ? code : 404;
            return View("Status", Response.StatusCode);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        [IgnoreAntiforgeryToken]
        public IActionResult Error()
        {
            Response.StatusCode = 500;
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}
