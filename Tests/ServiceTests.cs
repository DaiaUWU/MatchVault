using MatchVault.Data;
using MatchVault.Models;
using MatchVault.Services;
using MatchVault.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MatchVault.Tests;

public sealed class ServiceTests : IAsyncLifetime
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private ApplicationDbContext db = null!;
    private MatchCatalogService catalog = null!;
    private CommunityService community = null!;

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();
        db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        db.Users.AddRange(
            new IdentityUser { Id = "alice", UserName = "Alice" },
            new IdentityUser { Id = "bob", UserName = "Bob" });
        for (var i = 1; i <= 8; i++)
            db.Matches.Add(new Match
            {
                Id = i, Title = $"Match {i}", Wrestler1 = i == 1 ? "Cody" : "Alex",
                Wrestler2 = "Roman", Promotion = i < 4 ? "WWE" : "Demo",
                Event = "Test Event", MatchDate = new DateTime(2025, 1, i),
                Rating = i == 8 ? null : i
            });
        await db.SaveChangesAsync();
        catalog = new MatchCatalogService(db);
        community = new CommunityService(db);
    }

    [Fact]
    public async Task PaginationUsesStableOrderAndClampsPage()
    {
        var first = await catalog.SearchAsync(null, null, null, -2);
        Assert.Equal(1, first.Page);
        Assert.Equal(8, first.TotalCount);
        Assert.Equal(6, first.Items.Count);
        Assert.Equal(8, first.Items[0].Id);
        Assert.Equal(2, first.TotalPages);
        var last = await catalog.SearchAsync(null, null, null, int.MaxValue);
        Assert.Equal(2, last.Page);
        Assert.Equal(new[] { 2, 1 }, last.Items.Select(m => m.Id).ToArray());
    }

    [Fact]
    public async Task SearchAndPromotionFilterWorkTogether()
    {
        var found = await catalog.SearchAsync(" Cody ", "WWE", null, 1);
        Assert.Single(found.Items);
        Assert.Equal(1, found.Items[0].Id);
        Assert.Equal(new[] { "Demo", "WWE" }, found.Promotions);
        var empty = await catalog.SearchAsync("not present", "WWE", null, 1);
        Assert.Empty(empty.Items);
        Assert.Equal(1, empty.TotalPages);
    }

    [Theory]
    [InlineData("oldest", 1)]
    [InlineData("rating_high", 7)]
    [InlineData("rating_low", 1)]
    [InlineData("title", 1)]
    [InlineData("unknown", 8)]
    public async Task SortOrdersAreSupported(string sort, int expectedFirst)
    {
        var page = await catalog.SearchAsync(null, null, sort, 1);
        Assert.Equal(expectedFirst, page.Items[0].Id);
    }

    [Fact]
    public async Task FavoritesArePrivateAndAddingTwiceIsIdempotent()
    {
        Assert.Equal(CommunityResult.Success, await community.AddFavoriteAsync("alice", 1));
        Assert.Equal(CommunityResult.Success, await community.AddFavoriteAsync("alice", 1));
        Assert.Single(await community.GetFavoritesAsync("alice"));
        Assert.Empty(await community.GetFavoritesAsync("bob"));
        await community.RemoveFavoriteAsync("bob", 1);
        Assert.Single(await community.GetFavoritesAsync("alice"));
        await community.RemoveFavoriteAsync("alice", 1);
        Assert.Empty(await community.GetFavoritesAsync("alice"));
        Assert.Equal(CommunityResult.NotFound, await community.AddFavoriteAsync("alice", 999));
    }

    [Fact]
    public async Task ReviewCanBeCreatedEditedAndLoaded()
    {
        var initial = await community.GetReviewInputAsync("alice", 1);
        Assert.Equal(8, initial.Score);
        Assert.Equal(string.Empty, initial.Comment);
        Assert.Equal(CommunityResult.Success, await community.SaveReviewAsync("alice",
            new ReviewInput { MatchId = 1, Score = 9, Comment = "  Great match!  " }));
        var saved = Assert.Single(await community.GetReviewsAsync(1));
        Assert.Equal("Great match!", saved.Comment);
        Assert.Equal("Alice", saved.User.UserName);
        var input = await community.GetReviewInputAsync("alice", 1);
        input.Score = 7;
        input.Comment = "Updated review.";
        Assert.Equal(CommunityResult.Success, await community.SaveReviewAsync("alice", input));
        var updated = Assert.Single(await community.GetReviewsAsync(1));
        Assert.Equal(saved.Id, updated.Id);
        Assert.Equal(7, updated.Score);
    }

    [Theory]
    [InlineData(0, "Looks good")]
    [InlineData(11, "Looks good")]
    [InlineData(8, "  ")]
    [InlineData(8, "ab")]
    public async Task ReviewValidationRejectsInvalidInput(int score, string comment)
    {
        Assert.Equal(CommunityResult.Invalid, await community.SaveReviewAsync("alice",
            new ReviewInput { MatchId = 1, Score = score, Comment = comment }));
        Assert.Empty(await community.GetReviewsAsync(1));
    }

    [Fact]
    public async Task ReviewsRequireExistingMatch()
    {
        Assert.Equal(CommunityResult.NotFound, await community.SaveReviewAsync("alice",
            new ReviewInput { MatchId = 999, Score = 8, Comment = "Good match" }));
    }

    [Fact]
    public async Task ReviewDeletionChecksOwnershipAndAdministratorRole()
    {
        await community.SaveReviewAsync("alice", new ReviewInput { MatchId = 1, Score = 8, Comment = "Good match" });
        var review = Assert.Single(await community.GetReviewsAsync(1));
        Assert.Equal(CommunityResult.NotFound, await community.DeleteReviewAsync("bob", review.Id, false));
        Assert.Equal(CommunityResult.Success, await community.DeleteReviewAsync("bob", review.Id, true));
        Assert.Empty(await community.GetReviewsAsync(1));
        await community.SaveReviewAsync("alice", new ReviewInput { MatchId = 1, Score = 8, Comment = "Good match" });
        var another = Assert.Single(await community.GetReviewsAsync(1));
        Assert.Equal(CommunityResult.Success, await community.DeleteReviewAsync("alice", another.Id, false));
    }

    [Fact]
    public async Task DatabaseRejectsOutOfRangeScore()
    {
        db.Reviews.Add(new MatchReview { MatchId = 1, UserId = "alice", Score = 11, Comment = "Invalid" });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    public async Task DisposeAsync()
    {
        await db.DisposeAsync();
        await connection.DisposeAsync();
    }
}
