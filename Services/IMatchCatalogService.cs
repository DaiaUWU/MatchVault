using MatchVault.ViewModels;

namespace MatchVault.Services;

public interface IMatchCatalogService
{
    Task<PagedMatches> SearchAsync(string? search, string? promotion, string? sort, int page);
}
