using MatchVault.Models;
using MatchVault.ViewModels;

namespace MatchVault.Services;

public enum CommunityResult { Success, NotFound, Invalid }

public interface ICommunityService
{
    Task<IReadOnlyList<FavoriteMatch>> GetFavoritesAsync(string userId);
    Task<CommunityResult> AddFavoriteAsync(string userId, int matchId);
    Task RemoveFavoriteAsync(string userId, int matchId);
    Task<IReadOnlyList<MatchReview>> GetReviewsAsync(int matchId);
    Task<ReviewInput> GetReviewInputAsync(string userId, int matchId);
    Task<CommunityResult> SaveReviewAsync(string userId, ReviewInput input);
    Task<CommunityResult> DeleteReviewAsync(string userId, int reviewId, bool isAdministrator);
}
