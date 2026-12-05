using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Persistence;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class CheckInOpsScanTests
{
    private const string Prefix = "api/checkin-ops";
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 1, 30, 0, TimeSpan.Zero);

    [LocalDbExcelFact]
    public async Task RosterAvatarRequiresMembershipAndSupportsUploadAndRemoval()
    {
        var directory = Path.Combine(Path.GetTempPath(), "CheckInAvatarTests_" + Guid.NewGuid().ToString("N"));
        await using var fixture = await CheckInApiFixture.StartAsync();
        var personId = Guid.NewGuid();
        var outsideRoster = Guid.NewGuid();
        var sessionId = Guid.Empty;
        await fixture.RunInScopeAsync(async services =>
        {
            services.GetRequiredService<IConfiguration>()["CheckInAvatars:Directory"] = directory;
            var db = services.GetRequiredService<AppDbContext>();
            var year = new NamHoc { TenNamHoc = "Năm thử ảnh", TuNgay = new(2026, 8, 1), DenNgay = new(2027, 7, 31) };
            var lop = new Lop { NamHocId = year.Id, TenLop = "Lớp thử ảnh", PhanNganh = PhanNganh.AuNhi };
            var session = new AttendanceSession
            {
                YearId = year.Id, ClassId = lop.Id, ClassName = lop.TenLop, Date = new(2026, 12, 7),
                OpensAtUtc = Now, ClosesAtUtc = Now.AddHours(1), StudentAttendanceEnabled = true, UpdatedAt = Now
            };
            db.AddRange(year, lop, session, new AttendanceRosterEntry
            {
                SessionId = session.Id, PersonId = personId, PersonType = AttendancePersonType.Student,
                SaintName = "Maria", FamilyName = "Nguyễn", GivenName = "An"
            });
            await db.SaveChangesAsync();
            sessionId = session.Id;
        });

        var client = fixture.Client;
        var path = $"{Prefix}/sessions/{sessionId}/people/Student/{personId}/avatar";
        using var anonymous = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using var login = await WriteAsync(client, "auth/login", await CsrfAsync(client),
            new { email = CheckInApiFixture.Email, password = CheckInApiFixture.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var csrf = await CsrfAsync(client);
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4z8DwHwAFAAH/iZk9HQAAAABJRU5ErkJggg==");
        try
        {
            using var missing = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            using var withoutCsrf = await UploadAsync(path, png, null);
            Assert.Equal(HttpStatusCode.BadRequest, withoutCsrf.StatusCode);
            using var wrongPerson = await UploadAsync(path.Replace(personId.ToString(), outsideRoster.ToString()), png, csrf);
            Assert.Equal(HttpStatusCode.NotFound, wrongPerson.StatusCode);
            using var malformed = await UploadAsync(path, [137, 80, 78, 71], csrf);
            Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
            using var uploaded = await UploadAsync(path, png, csrf);
            Assert.Equal(HttpStatusCode.NoContent, uploaded.StatusCode);

            using var image = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, image.StatusCode);
            Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);
            Assert.True(image.Headers.CacheControl?.NoStore);
            Assert.Equal(png.Take(8), (await image.Content.ReadAsByteArrayAsync()).Take(8));

            using var remove = new HttpRequestMessage(HttpMethod.Delete, path);
            remove.Headers.Add("X-CSRF-TOKEN", csrf);
            using var removed = await client.SendAsync(remove);
            Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
            using var afterRemoval = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.NotFound, afterRemoval.StatusCode);
        }
        finally
        {
            var savedImage = Path.Combine(directory, "ThieuNhi", personId.ToString("N") + ".png");
            if (File.Exists(savedImage))
                File.Delete(savedImage);
            if (Directory.Exists(Path.GetDirectoryName(savedImage)))
                Directory.Delete(Path.GetDirectoryName(savedImage)!);
            if (Directory.Exists(directory))
                Directory.Delete(directory);
        }

        async Task<HttpResponseMessage> UploadAsync(string route, byte[] data, string? token)
        {
            using var content = new MultipartFormDataContent();
            using var file = new ByteArrayContent(data);
            file.Headers.ContentType = new("image/png");
            content.Add(file, "file", "avatar.png");
            using var request = new HttpRequestMessage(HttpMethod.Put, route) { Content = content };
            if (token is not null) request.Headers.Add("X-CSRF-TOKEN", token);
            return await client.SendAsync(request);
        }
    }

    [LocalDbExcelFact]
    public async Task CookieScanReusesReceiptAndPrintDoesNotRotateExistingCard()
    {
        await using var fixture = await CheckInApiFixture.StartAsync(services => services.AddSingleton<TimeProvider>(new Clock()));
        Guid sessionId = default, studentId = default;
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            var year = new NamHoc { TenNamHoc = "Năm thử thẻ", TuNgay = new(2026, 8, 1), DenNgay = new(2027, 7, 31) };
            var lop = new Lop { NamHocId = year.Id, TenLop = "Lớp thử thẻ", PhanNganh = PhanNganh.AuNhi };
            var student = new ThieuNhi { TenThanh = "Maria", HoTenDem = "Nguyễn", Ten = "An", NgaySinh = new(2016, 8, 4) };
            var session = new AttendanceSession
            {
                YearId = year.Id, ClassId = lop.Id, ClassName = lop.TenLop, Date = new(2026, 12, 7),
                OpensAtUtc = Now.AddMinutes(-15), ClosesAtUtc = Now.AddMinutes(15),
                StudentAttendanceEnabled = true, CatechistAttendanceEnabled = true, UpdatedAt = Now
            };
            db.AddRange(year, lop, student, session, new AttendanceRosterEntry
            {
                SessionId = session.Id, PersonId = student.Id, PersonType = AttendancePersonType.Student,
                SaintName = student.TenThanh, FamilyName = student.HoTenDem, GivenName = student.Ten
            });
            await db.SaveChangesAsync();
            (sessionId, studentId) = (session.Id, student.Id);
        });

        var client = fixture.Client;
        var path = $"sessions/{sessionId}/students/check-ins";
        const string sample = "test-card-credential";
        var input = new { credential = sample, clientRequestId = "ops-printed-card-001", method = "QR" };
        using var anonymous = await client.PostAsJsonAsync($"{Prefix}/{path}", input);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var initialCsrf = await CsrfAsync(client);
        using var login = await WriteAsync(client, "auth/login", initialCsrf,
            new { email = CheckInApiFixture.Email, password = CheckInApiFixture.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var csrf = await CsrfAsync(client);

        using var noCsrf = await client.PostAsJsonAsync($"{Prefix}/{path}", input);
        Assert.Equal(HttpStatusCode.BadRequest, noCsrf.StatusCode);

        var card = $"sessions/{sessionId}/cards/Student/{studentId}/qr";
        using var absent = await client.GetAsync($"{Prefix}/{card}");
        Assert.Equal(HttpStatusCode.NotFound, absent.StatusCode);
        using var outOfRoster = await WriteAsync(client, $"sessions/{sessionId}/cards/Student/{Guid.NewGuid()}/qr", csrf);
        Assert.Equal(HttpStatusCode.NotFound, outOfRoster.StatusCode);

        using var issued = await WriteAsync(client, card, csrf);
        Assert.Equal(HttpStatusCode.NoContent, issued.StatusCode);
        using var firstPrint = await client.GetAsync($"{Prefix}/{card}");
        Assert.Equal(HttpStatusCode.OK, firstPrint.StatusCode);
        Assert.Equal("image/png", firstPrint.Content.Headers.ContentType?.MediaType);
        Assert.True(firstPrint.Headers.CacheControl?.NoStore);
        var png = await firstPrint.Content.ReadAsByteArrayAsync();
        Assert.Equal(new byte[] { 137, 80, 78, 71 }, png.Take(4));

        using var retryIssue = await WriteAsync(client, card, csrf);
        Assert.Equal(HttpStatusCode.NoContent, retryIssue.StatusCode);
        using var secondPrint = await client.GetAsync($"{Prefix}/{card}");
        Assert.Equal(png, await secondPrint.Content.ReadAsByteArrayAsync());

        var credential = "";
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            credential = await db.PersonQrCodes.Where(x => x.ThieuNhiId == studentId).Select(x => x.Code).SingleAsync();
        });
        using var scan = await WriteAsync(client, path, csrf, input with { credential = credential });
        Assert.Equal(HttpStatusCode.OK, scan.StatusCode);
        using var recorded = await CheckInApiFixture.ReadJson(scan);
        Assert.Equal("Created", recorded.RootElement.GetProperty("resultCode").GetString());
        Assert.Equal(studentId, recorded.RootElement.GetProperty("studentId").GetGuid());

        using var replay = await WriteAsync(client, path, csrf, input with { credential = credential });
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        using var repeated = await CheckInApiFixture.ReadJson(replay);
        Assert.Equal(recorded.RootElement.GetRawText(), repeated.RootElement.GetRawText());
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            Assert.Equal(1, await db.AttendanceRecords.CountAsync());
            Assert.Equal(1, await db.AttendanceReceipts.CountAsync());
        });
    }

    private static async Task<string> CsrfAsync(HttpClient client)
    {
        using var response = await client.GetAsync($"{Prefix}/auth/csrf");
        response.EnsureSuccessStatusCode();
        using var body = await CheckInApiFixture.ReadJson(response);
        return body.RootElement.GetProperty("requestToken").GetString()!;
    }

    private static async Task<HttpResponseMessage> WriteAsync(HttpClient client, string path, string csrf, object? body = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Prefix}/{path}");
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    private sealed class Clock : TimeProvider { public override DateTimeOffset GetUtcNow() => Now; }
}
