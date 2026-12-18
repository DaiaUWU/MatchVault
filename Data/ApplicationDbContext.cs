using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MatchVault.Models;

namespace MatchVault.Data;

public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Match> Matches => Set<Match>();
    public DbSet<Wrestler> Wrestlers => Set<Wrestler>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<MatchReview> Reviews => Set<MatchReview>();
    public DbSet<FavoriteMatch> Favorites => Set<FavoriteMatch>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Match>()
            .HasOne(m => m.WrestlingEvent)
            .WithMany()
            .HasForeignKey(m => m.EventId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Match>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_Matches_Rating", "[Rating] IS NULL OR ([Rating] >= 0 AND [Rating] <= 10)");
            t.HasCheckConstraint("CK_Matches_Duration", "[DurationMinutes] IS NULL OR [DurationMinutes] BETWEEN 1 AND 1440");
        });
        modelBuilder.Entity<MatchReview>().HasIndex(r => new { r.UserId, r.MatchId }).IsUnique();
        modelBuilder.Entity<MatchReview>().ToTable(t =>
            t.HasCheckConstraint("CK_Reviews_Score", "[Score] BETWEEN 1 AND 10"));
        modelBuilder.Entity<FavoriteMatch>().HasKey(f => new { f.UserId, f.MatchId });
    }
}
