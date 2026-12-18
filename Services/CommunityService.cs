using MatchVault.Data;
using MatchVault.Models;
using MatchVault.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace MatchVault.Services;

public class CommunityService(ApplicationDbContext db) : ICommunityService
{
    public async Task<IReadOnlyList<FavoriteMatch>> GetFavoritesAsync(string userId) =>
        await db.Favorites.AsNoTracking().Where(f => f.UserId == userId)
            .Include(f => f.Match).OrderByDescending(f => f.AddedAt).ToListAsync();

    public async Task<CommunityResult> AddFavoriteAsync(string userId, int matchId)
    {
        if (!await db.Matches.AnyAsync(m => m.Id == matchId))
            return CommunityResult.NotFound;
        if (await db.Favorites.AnyAsync(f => f.UserId == userId && f.MatchId == matchId))
            return CommunityResult.Success;

        var favorite = new FavoriteMatch { UserId = userId, MatchId = matchId, AddedAt = DateTime.UtcNow };
        db.Favorites.Add(favorite);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            db.Entry(favorite).State = EntityState.Detached;
            if (!await db.Favorites.AnyAsync(f => f.UserId == userId && f.MatchId == matchId))
                throw;
        }
        return CommunityResult.Success;
    }

    public async Task RemoveFavoriteAsync(string userId, int matchId)
    {
        // The user identity comes from the authenticated session, never from a form.
        await db.Favorites.Where(f => f.UserId == userId && f.MatchId == matchId).ExecuteDeleteAsync();
    }

    public async Task<IReadOnlyList<MatchReview>> GetReviewsAsync(int matchId) =>
        await db.Reviews.AsNoTracking().Where(r => r.MatchId == matchId)
            .Include(r => r.User).OrderByDescending(r => r.UpdatedAt).ThenBy(r => r.Id).ToListAsync();

    public async Task<ReviewInput> GetReviewInputAsync(string userId, int matchId)
    {
        var existing = await db.Reviews.AsNoTracking()
            .FirstOrDefaultAsync(r => r.UserId == userId && r.MatchId == matchId);
        return new ReviewInput
        {
            MatchId = matchId,
            Score = existing?.Score ?? 8,
            Comment = existing?.Comment ?? string.Empty
        };
    }

    public async Task<CommunityResult> SaveReviewAsync(string userId, ReviewInput input)
    {
        var comment = input.Comment?.Trim() ?? string.Empty;
        if (input.Score is < 1 or > 10 || comment.Length is < 3 or > 1000)
            return CommunityResult.Invalid;
        if (!await db.Matches.AnyAsync(m => m.Id == input.MatchId))
            return CommunityResult.NotFound;
        var review = await db.Reviews.FirstOrDefaultAsync(r =>
            r.UserId == userId && r.MatchId == input.MatchId);
        if (review == null)
        {
            review = new MatchReview { UserId = userId, MatchId = input.MatchId };
            db.Reviews.Add(review);
        }
        review.Score = input.Score;
        review.Comment = comment;
        review.UpdatedAt = DateTime.UtcNow;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            // A concurrent first review may violate the unique index.
            db.Entry(review).State = EntityState.Detached;
            return CommunityResult.Invalid;
        }
        return CommunityResult.Success;
    }

    public async Task<CommunityResult> DeleteReviewAsync(string userId, int reviewId, bool isAdministrator)
    {
        var deleted = await db.Reviews.Where(r => r.Id == reviewId &&
            (isAdministrator || r.UserId == userId)).ExecuteDeleteAsync();
        return deleted == 0 ? CommunityResult.NotFound : CommunityResult.Success;
    }
}
