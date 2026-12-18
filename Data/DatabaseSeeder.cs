using MatchVault.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MatchVault.Data;

public static class DatabaseSeeder
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        // SQL Server uses the checked-in migrations; tests use an isolated SQLite schema.
        if (db.Database.IsSqlServer())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();

        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        foreach (var role in new[] { RoleNames.User, RoleNames.Administrator })
        {
            if (!await roles.RoleExistsAsync(role))
                Check(await roles.CreateAsync(new IdentityRole(role)));
        }

        // Credentials are supplied via user secrets / environment variables, never in the repository.
        var email = configuration["Seed:AdminEmail"];
        var password = configuration["Seed:AdminPassword"];
        if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password))
        {
            var admin = await users.FindByEmailAsync(email);
            if (admin == null)
            {
                admin = new IdentityUser { Email = email, UserName = "vault-admin" };
                Check(await users.CreateAsync(admin, password));
                Check(await users.AddToRoleAsync(admin, RoleNames.User));
                Check(await users.AddToRoleAsync(admin, RoleNames.Administrator));
            }
            else if (!await users.IsInRoleAsync(admin, RoleNames.Administrator))
            {
                // Do not automatically promote a previously registered account.
                throw new InvalidOperationException("The configured administrator email already belongs to a non-admin account.");
            }
        }

        if (!configuration.GetValue<bool>("Seed:DemoData") || await db.Events.AnyAsync() || await db.Matches.AnyAsync() || await db.Wrestlers.AnyAsync())
            return;

        var event2024 = new Event
        {
            Name = "WrestleMania 40",
            Promotion = "WWE",
            EventDate = new DateTime(2024, 4, 7),
            Venue = "Lincoln Financial Field",
            Location = "Philadelphia, Pennsylvania, USA",
            Description = "The event featured Cody Rhodes against Roman Reigns in the Night 2 main event."
        };
        db.Events.Add(event2024);
        db.Wrestlers.AddRange(
            new Wrestler { Name = "Cody Rhodes", Country = "United States", Promotion = "WWE" },
            new Wrestler { Name = "Roman Reigns", Country = "United States", Promotion = "WWE" });
        db.Matches.Add(new Match
        {
            Title = "Cody Rhodes vs. Roman Reigns",
            Wrestler1 = "Cody Rhodes",
            Wrestler2 = "Roman Reigns",
            Promotion = event2024.Promotion,
            Event = event2024.Name,
            WrestlingEvent = event2024,
            MatchDate = event2024.EventDate,
            MatchType = "Bloodline Rules",
            Winner = "Cody Rhodes",
            Rating = 9.5,
            DurationMinutes = 33,
            Description = "Sample match from the original MatchVault collection. Cody Rhodes won the championship."
        });
        // Fictional records provide a larger catalog for demonstrating filtering and pagination.
        var demoNames = new[] { "Alex Storm", "Riley Hart", "Morgan Blaze", "Jordan Knight" };
        foreach (var name in demoNames)
            db.Wrestlers.Add(new Wrestler { Name = name, Promotion = "Vault Demo", Biography = "Fictional demo wrestler." });
        for (var i = 1; i <= 3; i++)
        {
            var demoEvent = new Event
            {
                Name = $"Vault Demo Night {i}", Promotion = "Vault Demo",
                EventDate = new DateTime(2025, i, 15), Description = "Fictional event for testing the catalog."
            };
            db.Events.Add(demoEvent);
            for (var j = 0; j < 4; j++)
            {
                var wrestler1 = demoNames[j];
                var wrestler2 = demoNames[(j + i) % demoNames.Length];
                db.Matches.Add(new Match
                {
                    Title = $"{wrestler1} vs. {wrestler2}",
                    Wrestler1 = wrestler1, Wrestler2 = wrestler2, Winner = wrestler1,
                    Event = demoEvent.Name, Promotion = demoEvent.Promotion,
                    WrestlingEvent = demoEvent, MatchDate = demoEvent.EventDate,
                    Rating = 5 + j, DurationMinutes = 12 + j, MatchType = "Singles",
                    Description = "Fictional match for testing the catalog."
                });
            }
        }
        await db.SaveChangesAsync();
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
