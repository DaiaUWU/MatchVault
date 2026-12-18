using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using MatchVault.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace MatchVault.Tests;

public sealed class WebTests : IClassFixture<WebTests.TestApplication>
{
    public sealed class TestApplication : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Seed:AdminEmail"] = "admin@example.invalid",
                    ["Seed:AdminPassword"] = "TestOnly!12345"
                }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
                services.AddSingleton(_ =>
                {
                    var connection = new SqliteConnection("Data Source=:memory:");
                    connection.Open();
                    return connection;
                });
                services.AddDbContext<ApplicationDbContext>((sp, options) =>
                    options.UseSqlite(sp.GetRequiredService<SqliteConnection>()));
            });
        }
    }

    private readonly HttpClient client;
    public WebTests(TestApplication factory)
    {
        client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Matches")]
    [InlineData("/Events")]
    [InlineData("/Wrestlers")]
    [InlineData("/Account/Login")]
    [InlineData("/Account/Register")]
    [InlineData("/Matches/Details/1")]
    public async Task PublicPagesReturnHtml(string path)
    {
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("MatchVault", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("/Collection")]
    [InlineData("/Matches/Create")]
    [InlineData("/Admin/Dashboard")]
    public async Task AnonymousUsersCannotAccessProtectedPages(string path)
    {
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task MissingPageShowsCustom404()
    {
        using var response = await client.GetAsync("/Matches/Details/99999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("This page is not in the vault", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task MemberRegistrationFavoriteAndReviewFlow()
    {
        var email = "fan@example.invalid";
        using var register = await PostForm("/Account/Register", new()
        {
            ["UserName"] = "testfan",
            ["Email"] = email,
            ["Password"] = "TestOnly!12345",
            ["ConfirmPassword"] = "TestOnly!12345"
        });
        Assert.Equal(HttpStatusCode.Redirect, register.StatusCode);
        // User role must not allow administrative catalog changes.
        using var denied = await client.GetAsync("/Matches/Create");
        Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);
        Assert.Contains("AccessDenied", denied.Headers.Location?.OriginalString);
        // A state-changing request without a CSRF token is rejected.
        using var invalid = await client.PostAsync("/Collection/Add", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["matchId"] = "1" }));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var added = await PostForm("/Matches/Details/1", new() { ["matchId"] = "1" }, "/Collection/Add");
        Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
        Assert.Contains("Cody Rhodes", await client.GetStringAsync("/Collection"));

        using var review = await PostForm("/Reviews/Edit?matchId=1", new()
        {
            ["MatchId"] = "1", ["Score"] = "9", ["Comment"] = "<script>alert(1)</script> Excellent."
        }, "/Reviews/Edit");
        Assert.Equal(HttpStatusCode.Redirect, review.StatusCode);
        var details = await client.GetStringAsync("/Matches/Details/1");
        Assert.Contains("Excellent.", details);
        Assert.Contains("&lt;script&gt;", details);
        Assert.DoesNotContain("<script>alert(1)</script>", details);
    }

    [Fact]
    public async Task AdministratorCanOpenAreaAndCreatePage()
    {
        using var login = await PostForm("/Account/Login", new()
        {
            ["Email"] = "admin@example.invalid",
            ["Password"] = "TestOnly!12345"
        });
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Contains("Administration", await client.GetStringAsync("/Admin/Dashboard"));
        using var createPage = await client.GetAsync("/Matches/Create");
        Assert.Equal(HttpStatusCode.OK, createPage.StatusCode);
        using var created = await PostForm("/Events/Create", new()
        {
            ["Name"] = "Integration test event",
            ["Promotion"] = "Test",
            ["EventDate"] = "2025-03-01"
        });
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        Assert.Contains("Integration test event", await client.GetStringAsync("/Events"));
    }

    private async Task<HttpResponseMessage> PostForm(string formPath, Dictionary<string, string> fields,
        string? submitPath = null)
    {
        var html = await client.GetStringAsync(formPath);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(token.Success, "Anti-forgery token was not rendered.");
        fields["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups[1].Value);
        return await client.PostAsync(submitPath ?? formPath, new FormUrlEncodedContent(fields));
    }
}
