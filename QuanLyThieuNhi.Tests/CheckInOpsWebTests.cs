using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Persistence;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class CheckInOpsWebTests
{
    private const string Api = "api/checkin-ops";
    private static readonly DateOnly Monday = new(2026, 12, 7);

    [LocalDbExcelFact]
    public async Task WebCookieRequiresCsrfForBothLoginAndLogout()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var client = fixture.Client;

        using var anonymous = await client.GetAsync($"{Api}/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using var noToken = await client.PostAsJsonAsync($"{Api}/auth/login",
            new { email = CheckInApiFixture.Email, password = CheckInApiFixture.Password });
        Assert.Equal(HttpStatusCode.BadRequest, noToken.StatusCode);
        var anonymousToken = await CsrfAsync(client);
        using var wrongToken = await SendAsync(client, HttpMethod.Post, "auth/login", "wrong-token",
            new { email = CheckInApiFixture.Email, password = CheckInApiFixture.Password });
        Assert.Equal(HttpStatusCode.BadRequest, wrongToken.StatusCode);
        using var wrongPassword = await SendAsync(client, HttpMethod.Post, "auth/login", anonymousToken,
            new { email = CheckInApiFixture.Email, password = "bad-credentials" });
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        using var login = await SendAsync(client, HttpMethod.Post, "auth/login", anonymousToken,
            new { email = CheckInApiFixture.Email, password = CheckInApiFixture.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Contains(login.Headers.GetValues("Set-Cookie"), value => value.Contains("httponly", StringComparison.OrdinalIgnoreCase));
        using var me = await client.GetAsync($"{Api}/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        using var meJson = await CheckInApiFixture.ReadJson(me);
        Assert.Equal(fixture.AdminId, meJson.RootElement.GetProperty("id").GetGuid());
        Assert.Equal(CheckInApiFixture.Email, meJson.RootElement.GetProperty("email").GetString());
        Assert.NotEmpty(meJson.RootElement.GetProperty("permissions").EnumerateArray());
        Assert.False(meJson.RootElement.TryGetProperty("accessToken", out _));
        Assert.False(meJson.RootElement.TryGetProperty("refreshToken", out _));

        using var android = await client.GetAsync("api/v1/catalog/years");
        Assert.Equal(HttpStatusCode.Unauthorized, android.StatusCode);
        using var logoutMissingToken = await client.PostAsync($"{Api}/auth/logout", null);
        Assert.Equal(HttpStatusCode.BadRequest, logoutMissingToken.StatusCode);
        using var logoutOldToken = await SendAsync(client, HttpMethod.Post, "auth/logout", anonymousToken);
        Assert.Equal(HttpStatusCode.BadRequest, logoutOldToken.StatusCode);
        var currentToken = await CsrfAsync(client);
        using var logout = await SendAsync(client, HttpMethod.Post, "auth/logout", currentToken);
        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);
        using var loggedOut = await client.GetAsync($"{Api}/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, loggedOut.StatusCode);
    }

    [LocalDbExcelFact]
    public async Task ExistingIdentityCookieCanReadOpsSchedules()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var scope = await SeedAsync(fixture);
        using var cookie = await fixture.Client.PostAsJsonAsync("api/Auth/login",
            new { userName = CheckInApiFixture.UserName, password = CheckInApiFixture.Password });
        Assert.Equal(HttpStatusCode.OK, cookie.StatusCode);

        using var response = await fixture.Client.GetAsync($"{Api}/schedules?yearId={scope.Year}&classId={scope.Class}");
        await RequireStatus(response, HttpStatusCode.OK);
        using var document = await CheckInApiFixture.ReadJson(response);
        Assert.Empty(document.RootElement.GetProperty("items").EnumerateArray());
    }

    [LocalDbExcelFact]
    public async Task WeeklySchedulesGenerateTwoLocalSlots_KeepIdsAndApplyFutureException()
    {
        var clock = new WebClock(new DateTimeOffset(2026, 12, 6, 0, 0, 0, TimeSpan.Zero));
        await using var fixture = await CheckInApiFixture.StartAsync(services => services.AddSingleton<TimeProvider>(clock));
        var scope = await SeedAsync(fixture);
        var client = fixture.Client;
        var csrf = await LoginAsync(client);
        var first = await CreateScheduleAsync(client, csrf, scope, "08:00:00", "09:00:00");
        var second = await CreateScheduleAsync(client, csrf, scope, "09:00:00", "10:00:00");

        using var overlapping = await SendAsync(client, HttpMethod.Post, "schedules", csrf,
            Schedule(scope, "08:30:00", "09:30:00"));
        Assert.Equal(HttpStatusCode.Conflict, overlapping.StatusCode);

        await GenerateAsync(client, csrf, scope, Monday, Monday);
        var initial = await SessionsAsync(client, scope, Monday, Monday);
        Assert.Equal(2, initial.Length);
        var firstSession = Assert.Single(initial, session => session.OpensAt == Monday.ToDateTime(new(1, 0), DateTimeKind.Utc));
        var secondSession = Assert.Single(initial, session => session.OpensAt == Monday.ToDateTime(new(2, 0), DateTimeKind.Utc));
        Assert.NotEqual(firstSession.Id, secondSession.Id);
        Assert.Equal(Monday, firstSession.Date);
        Assert.Equal("Scheduled", firstSession.Status);

        await GenerateAsync(client, csrf, scope, Monday, Monday);
        Assert.Equal(initial, await SessionsAsync(client, scope, Monday, Monday));

        using var moved = await SendAsync(client, HttpMethod.Put, $"schedules/{first}/exceptions/{Monday:yyyy-MM-dd}", csrf,
            new { cancelled = false, opensAt = "07:30:00", closesAt = "08:30:00",
                studentAttendanceEnabled = true, catechistAttendanceEnabled = true });
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        using var cancelled = await SendAsync(client, HttpMethod.Put, $"schedules/{second}/exceptions/{Monday:yyyy-MM-dd}", csrf,
            new { cancelled = true });
        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);
        await GenerateAsync(client, csrf, scope, Monday, Monday);
        var updated = await SessionsAsync(client, scope, Monday, Monday);
        var rescheduled = Assert.Single(updated, session => session.Id == firstSession.Id);
        Assert.Equal(Monday.ToDateTime(new(0, 30), DateTimeKind.Utc), rescheduled.OpensAt);
        Assert.True(Assert.Single(updated, session => session.Id == secondSession.Id).Cancelled);
    }

    private static async Task<Guid> CreateScheduleAsync(HttpClient client, string csrf, Catalog scope, string opens, string closes)
    {
        using var response = await SendAsync(client, HttpMethod.Post, "schedules", csrf, Schedule(scope, opens, closes));
        await RequireStatus(response, HttpStatusCode.OK);
        using var body = await CheckInApiFixture.ReadJson(response);
        return body.RootElement.GetProperty("id").GetGuid();
    }

    private static object Schedule(Catalog scope, string opens, string closes) => new
    {
        yearId = scope.Year,
        classId = scope.Class,
        dayOfWeek = (int)DayOfWeek.Monday,
        fromDate = Monday,
        untilDate = Monday.AddMonths(1),
        opensAt = opens,
        closesAt = closes,
        studentAttendanceEnabled = true,
        catechistAttendanceEnabled = true
    };

    private static async Task GenerateAsync(HttpClient client, string csrf, Catalog scope, DateOnly from, DateOnly until)
    {
        using var response = await SendAsync(client, HttpMethod.Post, "sessions/generate", csrf,
            new { yearId = scope.Year, classId = scope.Class, fromDate = from, untilDate = until });
        await RequireStatus(response, HttpStatusCode.OK);
    }

    private static async Task<Session[]> SessionsAsync(HttpClient client, Catalog scope, DateOnly from, DateOnly until)
    {
        using var response = await client.GetAsync($"{Api}/sessions?yearId={scope.Year}&classId={scope.Class}&fromDate={from:yyyy-MM-dd}&untilDate={until:yyyy-MM-dd}");
        await RequireStatus(response, HttpStatusCode.OK);
        using var body = await CheckInApiFixture.ReadJson(response);
        return body.RootElement.GetProperty("items").EnumerateArray()
            .Select(row => new Session(row.GetProperty("id").GetGuid(), DateOnly.Parse(row.GetProperty("date").GetString()!),
                row.GetProperty("opensAtUtc").GetDateTimeOffset(), row.GetProperty("cancelled").GetBoolean(),
                row.GetProperty("status").GetString()!)).OrderBy(row => row.OpensAt).ToArray();
    }

    private static async Task<string> LoginAsync(HttpClient client)
    {
        var initial = await CsrfAsync(client);
        using var response = await SendAsync(client, HttpMethod.Post, "auth/login", initial,
            new { email = CheckInApiFixture.Email, password = CheckInApiFixture.Password });
        await RequireStatus(response, HttpStatusCode.OK);
        return await CsrfAsync(client);
    }

    private static async Task<string> CsrfAsync(HttpClient client)
    {
        using var response = await client.GetAsync($"{Api}/auth/csrf");
        await RequireStatus(response, HttpStatusCode.OK);
        using var json = await CheckInApiFixture.ReadJson(response);
        var token = json.RootElement.GetProperty("requestToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        return token;
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string route, string token, object? body = null)
    {
        using var request = new HttpRequestMessage(method, $"{Api}/{route}");
        request.Headers.Add("X-CSRF-TOKEN", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    private static async Task RequireStatus(HttpResponseMessage response, HttpStatusCode status)
    {
        if (response.StatusCode != status)
            Assert.Fail($"{response.RequestMessage?.RequestUri}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }

    private static async Task<Catalog> SeedAsync(CheckInApiFixture fixture)
    {
        var year = new NamHoc { TenNamHoc = "2026–2027 test", TuNgay = new(2026, 8, 1), DenNgay = new(2027, 7, 31) };
        var lop = new Lop { NamHocId = year.Id, TenLop = "Lớp thử lịch", PhanNganh = PhanNganh.AuNhi };
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            db.AddRange(year, lop);
            await db.SaveChangesAsync();
        });
        return new(year.Id, lop.Id);
    }

    private sealed record Catalog(Guid Year, Guid Class);
    private sealed record Session(Guid Id, DateOnly Date, DateTimeOffset OpensAt, bool Cancelled, string Status);
    private sealed class WebClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
