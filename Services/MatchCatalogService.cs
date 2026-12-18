using MatchVault.Data;
using MatchVault.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace MatchVault.Services;

public class MatchCatalogService(ApplicationDbContext db) : IMatchCatalogService
{
    private const int PageSize = 6;

    public async Task<PagedMatches> SearchAsync(string? search, string? promotion, string? sort, int page)
    {
        var query = db.Matches.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(m => m.Title.Contains(term) ||
                m.Wrestler1.Contains(term) || m.Wrestler2.Contains(term) ||
                m.Event.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(promotion))
            query = query.Where(m => m.Promotion == promotion);

        var sorted = sort switch
        {
            "oldest" => query.OrderBy(m => m.MatchDate),
            "rating_high" => query.OrderByDescending(m => m.Rating),
            "rating_low" => query.OrderBy(m => m.Rating == null).ThenBy(m => m.Rating),
            "title" => query.OrderBy(m => m.Title),
            _ => query.OrderByDescending(m => m.MatchDate)
        };
        var count = await query.CountAsync();
        var lastPage = Math.Max(1, (int)Math.Ceiling((double)count / PageSize));
        page = Math.Clamp(page, 1, lastPage);

        var items = await sorted.ThenBy(m => m.Id)
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();
        var promotions = await db.Matches.Select(m => m.Promotion)
            .Distinct().OrderBy(p => p).ToListAsync();

        return new PagedMatches(items, promotions, page, PageSize, count);
    }
}
