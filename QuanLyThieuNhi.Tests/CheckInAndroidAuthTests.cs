using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuanLyThieuNhi.Controllers;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Authorization;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Persistence;
using QuanLyThieuNhi.Persistence.Identity;
using QuanLyThieuNhi.Persistence.Seed;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class CheckInAndroidAuthTests
{
    [LocalDbExcelFact]
    public async Task LoginRotatesRefreshToken_RejectsReplayAndRevokesSession()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        using var login = await fixture.LoginAsync();
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var tokens = await CheckInApiFixture.ReadJson(login);
        var initial = tokens.RootElement;
        var key = initial.GetProperty("refreshToken").GetString()!;
        Assert.False(string.IsNullOrWhiteSpace(initial.GetProperty("accessToken").GetString()));
        Assert.True(initial.GetProperty("expiresAtUtc").GetDateTimeOffset() > DateTimeOffset.UtcNow);
        Assert.Equal(fixture.AdminId.ToString("D"), initial.GetProperty("user").GetProperty("id").GetString());
        Assert.Equal(CheckInApiFixture.Email, initial.GetProperty("user").GetProperty("email").GetString());
        var permissions = initial.GetProperty("user").GetProperty("permissions").GetString();
        Assert.True(long.TryParse(permissions, out var mask));
        Assert.NotEqual(0, mask & (1L << 11));

        var requests = await Task.WhenAll(fixture.RefreshAsync(key), fixture.RefreshAsync(key));
        try
        {
            var success = Assert.Single(requests, response => response.StatusCode == HttpStatusCode.OK);
            Assert.Single(requests, response => response.StatusCode == HttpStatusCode.Unauthorized);
            using var rotated = await CheckInApiFixture.ReadJson(success);
            var access = rotated.RootElement.GetProperty("accessToken").GetString()!;
            var refresh = rotated.RootElement.GetProperty("refreshToken").GetString()!;
            Assert.NotEqual(key, refresh);
            using var beforeLogout = await fixture.SendAuthenticatedAsync(HttpMethod.Get, "api/v1/catalog/years", access);
            Assert.Equal(HttpStatusCode.OK, beforeLogout.StatusCode);
            using var logout = await fixture.SendAuthenticatedAsync(HttpMethod.Post, "api/v1/auth/logout", access);
            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
            using var afterLogout = await fixture.SendAuthenticatedAsync(HttpMethod.Get, "api/v1/catalog/years", access);
            Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
            using var refreshRevoked = await fixture.RefreshAsync(refresh);
            Assert.Equal(HttpStatusCode.Unauthorized, refreshRevoked.StatusCode);
        }
        finally
        {
            foreach (var response in requests) response.Dispose();
        }
    }

    [LocalDbExcelFact]
    public async Task RejectsLockedAccountAtLoginAndOnActiveSession()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        using var login = await fixture.LoginAsync();
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var tokens = await CheckInApiFixture.ReadJson(login);
        await fixture.RunInScopeAsync(async services =>
        {
            var manager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await manager.FindByIdAsync(fixture.AdminId.ToString("D"));
            Assert.NotNull(user);
            Assert.True((await manager.SetLockoutEnabledAsync(user, true)).Succeeded);
            Assert.True((await manager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddHours(2))).Succeeded);
        });

        using var locked = await fixture.LoginAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
        using var bearer = await fixture.SendAuthenticatedAsync(HttpMethod.Get, "api/v1/catalog/years",
            tokens.RootElement.GetProperty("accessToken").GetString()!);
        Assert.Equal(HttpStatusCode.Unauthorized, bearer.StatusCode);
        using var refresh = await fixture.RefreshAsync(tokens.RootElement.GetProperty("refreshToken").GetString()!);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [LocalDbExcelFact]
    public async Task CookieLoginRemainsCompatibleAndCannotAuthenticateAndroidCatalog()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        using var login = await fixture.Client.PostAsJsonAsync("api/Auth/login",
            new { userName = CheckInApiFixture.UserName, password = CheckInApiFixture.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Contains(login.Headers.GetValues("Set-Cookie"), value => value.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal));
        using var json = await CheckInApiFixture.ReadJson(login);
        Assert.True(json.RootElement.GetProperty("succeeded").GetBoolean());
        Assert.Equal(CheckInApiFixture.UserName, json.RootElement.GetProperty("data").GetProperty("userName").GetString());

        using var bearerOnly = await fixture.Client.GetAsync("api/v1/catalog/years");
        Assert.Equal(HttpStatusCode.Unauthorized, bearerOnly.StatusCode);
    }

    [LocalDbExcelFact]
    public async Task ListsSchoolYearsWithAndroidNamesForAdministrator()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var year = new NamHoc { TenNamHoc = "Năm hiện hành", TuNgay = new(2026, 1, 1), DenNgay = new(2026, 12, 31) };
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            db.NamHocs.Add(year);
            await db.SaveChangesAsync();
        });
        using var login = await fixture.LoginAsync();
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var token = await CheckInApiFixture.ReadJson(login);
        using var response = await fixture.SendAuthenticatedAsync(HttpMethod.Get, "api/v1/catalog/years",
            token.RootElement.GetProperty("accessToken").GetString()!);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await CheckInApiFixture.ReadJson(response);
        var actual = Assert.Single(json.RootElement.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetGuid() == year.Id);
        Assert.Equal(year.Id, actual.GetProperty("id").GetGuid());
        Assert.Equal("Năm hiện hành", actual.GetProperty("name").GetString());
        Assert.Equal("2026-01-01", actual.GetProperty("startDate").GetString());
        Assert.Equal("2026-12-31", actual.GetProperty("endDate").GetString());
        Assert.Equal(JsonValueKind.True, actual.GetProperty("isActive").ValueKind);
    }
}

internal sealed class CheckInApiFixture : IAsyncDisposable
{
    public const string UserName = "android.test.admin";
    public const string Email = "android-admin@example.test";
    public const string Password = "Example-Strength-123!";
    private readonly ApiFactory _factory;

    private CheckInApiFixture(ApiFactory factory, HttpClient client) => (_factory, Client) = (factory, client);
    public HttpClient Client { get; }
    public Guid AdminId { get; private set; }

    public static async Task<CheckInApiFixture> StartAsync(Action<IServiceCollection>? overrides = null)
    {
        var factory = new ApiFactory(overrides);
        var fixture = new CheckInApiFixture(factory, factory.CreateClient(new()
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        }));
        try
        {
            await fixture.RunInScopeAsync(async services =>
            {
                await fixture.GetScratchDb(services).Database.MigrateAsync();
                await AuthorizationSeeder.SeedAsync(services.GetRequiredService<AppDbContext>(),
                    services.GetRequiredService<RoleManager<Role>>(), CancellationToken.None);
                var users = services.GetRequiredService<UserManager<ApplicationUser>>();
                var admin = new ApplicationUser { UserName = UserName, Email = Email, EmailConfirmed = true };
                var created = await users.CreateAsync(admin, Password);
                Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(error => error.Description)));
                Assert.True((await users.AddToRoleAsync(admin, AppRoles.Admin)).Succeeded);
                fixture.AdminId = admin.Id;
            });
            return fixture;
        }
        catch
        {
            await fixture.DisposeAsync();
            throw;
        }
    }

    public Task<HttpResponseMessage> LoginAsync(string email = Email, string password = Password) =>
        Client.PostAsJsonAsync("api/v1/auth/login", new { email, password, client = "mobile" });

    public Task<HttpResponseMessage> RefreshAsync(string refreshToken) =>
        Client.PostAsJsonAsync("api/v1/auth/refresh", new { refreshToken, client = "mobile" });

    public async Task<HttpResponseMessage> SendAuthenticatedAsync(HttpMethod method, string route, string bearer, object? body = null)
    {
        using var request = new HttpRequestMessage(method, route);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await Client.SendAsync(request);
    }

    public async Task RunInScopeAsync(Func<IServiceProvider, Task> run)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        await run(scope.ServiceProvider);
    }

    public static async Task<JsonDocument> ReadJson(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync());

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        try { await RunInScopeAsync(services => GetScratchDb(services).Database.EnsureDeletedAsync()); }
        finally { await _factory.DisposeAsync(); }
    }

    private AppDbContext GetScratchDb(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var connection = db.Database.GetDbConnection();
        if (!connection.Database.Equals(_factory.DatabaseName, StringComparison.Ordinal) ||
            !connection.DataSource.Equals(@"(localdb)\MSSQLLocalDB", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Check-in tests require this fixture's own LocalDB catalog.");
        return db;
    }

    private sealed class ApiFactory(Action<IServiceCollection>? overrides) : WebApplicationFactory<AuthController>
    {
        public string DatabaseName { get; } = $"CheckInApiTests_{Guid.NewGuid():N}";

        private string Connection =>
            $@"Server=(localdb)\MSSQLLocalDB;Database={DatabaseName};Integrated Security=true;TrustServerCertificate=true";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SQLConfiguration:ConnectionString"] = Connection,
                ["AuthorizationSeed:Enabled"] = "false",
                ["BootstrapAdmin:Enabled"] = "false",
                ["AndroidAuth:SigningKey"] = "Test-only-checkin-signing-key-at-least-32-characters",
                ["AndroidAuth:Issuer"] = "CheckInApiTests",
                ["AndroidAuth:Audience"] = "CheckInApiTests"
            }));
            builder.ConfigureServices(services =>
            {
                services.AddDbContext<AppDbContext>(options => options.UseSqlServer(Connection));
                overrides?.Invoke(services);
            });
        }
    }
}
