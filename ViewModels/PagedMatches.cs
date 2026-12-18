using MatchVault.Models;

namespace MatchVault.ViewModels;

public record PagedMatches(
    IReadOnlyList<Match> Items, IReadOnlyList<string> Promotions,
    int Page, int PageSize, int TotalCount)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));
}
