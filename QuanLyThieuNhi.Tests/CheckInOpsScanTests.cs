using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuanLyThieuNhi.Controllers;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Domain.Entities.Authorization;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Persistence;
using QuanLyThieuNhi.Persistence.Identity;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class CheckInOpsScanTests
{
    private const string Prefix = "api/checkin-ops";
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 1, 30, 0, TimeSpan.Zero);
    private static readonly byte[] AvatarPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4z8DwHwAFAAH/iZk9HQAAAABJRU5ErkJggg==");

    [LocalDbExcelFact]
    public async Task CatalogAvatarRoutesKeepCookieCsrfAndImageContractForBothProfileTypes()
    {
        var directory = Path.Combine(Path.GetTempPath(), "CheckInAvatarTests_" + Guid.NewGuid().ToString("N"));
        await using var fixture = await CheckInApiFixture.StartAsync();
        var student = new ThieuNhi { TenThanh = "Maria", HoTenDem = "Nguyễn", Ten = "An", NgaySinh = new(2016, 8, 4) };
        var catechist = new GiaoLyVien { TenThanh = "Maria", HoTenDem = "Nguyễn", Ten = "Bình" };
        const string operatorEmail = "avatar-operator@example.test";
        await fixture.RunInScopeAsync(async services =>
        {
            var routes = services.GetRequiredService<IActionDescriptorCollectionProvider>()
                .ActionDescriptors.Items.OfType<ControllerActionDescriptor>()
                .Where(action => action.AttributeRouteInfo?.Template?.EndsWith("/avatar", StringComparison.Ordinal) == true)
                .ToArray();
            AssertAvatarRoutes(routes, typeof(ThieuNhiController), $"{Prefix}/catalog-admin/people/{{personType}}/{{id:guid}}/avatar");
            AssertAvatarRoutes(routes, typeof(GiaoLyVienController), $"{Prefix}/catalog-admin/people/CATECHIST/{{id:guid}}/avatar");
            AssertAvatarRoutes(routes, typeof(ThieuNhiController), $"{Prefix}/students/{{id:guid}}/avatar");
            AssertAvatarRoutes(routes, typeof(GiaoLyVienController), $"{Prefix}/catechists/{{id:guid}}/avatar");
            AssertAvatarRoutes(routes, typeof(ThieuNhiController), "api/ThieuNhi/{id:guid}/avatar");
            AssertAvatarRoutes(routes, typeof(GiaoLyVienController), "api/GiaoLyVien/{id:guid}/avatar");
            AssertAvatarRoutes(routes, typeof(CheckInOpsController), $"{Prefix}/sessions/{{id:guid}}/people/{{personType}}/{{personId:guid}}/avatar");

            services.GetRequiredService<IConfiguration>()["CheckInAvatars:Directory"] = directory;
            var db = services.GetRequiredService<AppDbContext>();
            db.AddRange(student, catechist);
            await db.SaveChangesAsync();

            var users = services.GetRequiredService<UserManager<ApplicationUser>>();
            var roles = services.GetRequiredService<RoleManager<Role>>();
            var user = new ApplicationUser
            {
                UserName = "avatar-operator", Email = operatorEmail, EmailConfirmed = true, GiaoLyVienId = catechist.Id
            };
            Assert.True((await users.CreateAsync(user, CheckInApiFixture.Password)).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, AppRoles.User)).Succeeded);
            var role = await roles.FindByNameAsync(AppRoles.User);
            Assert.NotNull(role);
            db.Permissions.AddRange(
                new Permission { RoleId = role.Id, FunctionId = FunctionIds.BuoiDiemDanh, ActionId = ActionIds.ManageView },
                new Permission { RoleId = role.Id, FunctionId = FunctionIds.ThieuNhi, ActionId = ActionIds.View },
                new Permission { RoleId = role.Id, FunctionId = FunctionIds.GiaoLyVien, ActionId = ActionIds.View });
            await db.SaveChangesAsync();
        });

        const string catalog = Prefix + "/catalog-admin/people";
        string[] paths =
        [
            $"{catalog}/sTuDeNt/{student.Id}/avatar",
            $"{catalog}/cAtEcHiSt/{catechist.Id}/avatar",
            $"{Prefix}/students/{student.Id}/avatar",
            $"{Prefix}/catechists/{catechist.Id}/avatar",
            $"api/ThieuNhi/{student.Id}/avatar",
            $"api/GiaoLyVien/{catechist.Id}/avatar"
        ];
        var client = fixture.Client;
        foreach (var path in paths)
        {
            using var anonymous = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        }

        using var login = await WriteAsync(client, "auth/login", await CsrfAsync(client),
            new { email = CheckInApiFixture.Email, password = CheckInApiFixture.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var csrf = await CsrfAsync(client);
        using var invalid = await client.GetAsync($"{catalog}/unsupported/{student.Id}/avatar");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var invalidJson = await CheckInApiFixture.ReadJson(invalid);
        Assert.Equal("PERSON_TYPE_INVALID", invalidJson.RootElement.GetProperty("code").GetString());

        try
        {
            foreach (var path in paths)
            {
                using var missing = await client.GetAsync(path);
                Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
                using var withoutCsrf = await UploadAvatarAsync(client, path, AvatarPng, null);
                Assert.Equal(HttpStatusCode.BadRequest, withoutCsrf.StatusCode);
                using var uploaded = await UploadAvatarAsync(client, path, AvatarPng, csrf);
                Assert.Equal(HttpStatusCode.NoContent, uploaded.StatusCode);

                using var image = await client.GetAsync(path);
                Assert.Equal(HttpStatusCode.OK, image.StatusCode);
                Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);
                Assert.True(image.Headers.CacheControl?.NoStore);
                Assert.Equal(AvatarPng.Take(8), (await image.Content.ReadAsByteArrayAsync()).Take(8));

                using var remove = new HttpRequestMessage(HttpMethod.Delete, path);
                remove.Headers.Add("X-CSRF-TOKEN", csrf);
                using var removed = await client.SendAsync(remove);
                Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
                using var afterRemoval = await client.GetAsync(path);
                Assert.Equal(HttpStatusCode.NotFound, afterRemoval.StatusCode);
            }

            string[] profilePaths = [$"api/ThieuNhi/{student.Id}/avatar", $"api/GiaoLyVien/{catechist.Id}/avatar"];
            foreach (var path in profilePaths)
            {
                using var uploaded = await UploadAvatarAsync(client, path, AvatarPng, csrf);
                Assert.Equal(HttpStatusCode.NoContent, uploaded.StatusCode);
            }
            await fixture.RunInScopeAsync(async services =>
            {
                var roles = services.GetRequiredService<RoleManager<Role>>();
                var admin = await roles.FindByNameAsync(AppRoles.Admin);
                Assert.NotNull(admin);
                var db = services.GetRequiredService<AppDbContext>();
                var changed = await db.Permissions.Where(permission => permission.RoleId == admin.Id &&
                    permission.ActionId == ActionIds.Update &&
                    (permission.FunctionId == FunctionIds.ThieuNhi || permission.FunctionId == FunctionIds.GiaoLyVien))
                    .ExecuteDeleteAsync();
                Assert.Equal(2, changed);
            });
            foreach (var path in profilePaths)
            {
                using var image = await client.GetAsync(path);
                Assert.Equal(HttpStatusCode.OK, image.StatusCode);
                using var forbiddenUpload = await UploadAvatarAsync(client, path, AvatarPng, csrf);
                Assert.Equal(HttpStatusCode.Forbidden, forbiddenUpload.StatusCode);
                using var remove = new HttpRequestMessage(HttpMethod.Delete, path);
                remove.Headers.Add("X-CSRF-TOKEN", csrf);
                using var forbiddenRemoval = await client.SendAsync(remove);
                Assert.Equal(HttpStatusCode.Forbidden, forbiddenRemoval.StatusCode);
            }

            using var logout = await WriteAsync(client, "auth/logout", csrf);
            Assert.Equal(HttpStatusCode.OK, logout.StatusCode);
            using var operatorLogin = await WriteAsync(client, "auth/login", await CsrfAsync(client),
                new { email = operatorEmail, password = CheckInApiFixture.Password });
            Assert.Equal(HttpStatusCode.OK, operatorLogin.StatusCode);
            foreach (var path in paths)
            {
                using var forbidden = await client.GetAsync(path);
                Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
            }
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    private static void AssertAvatarRoutes(ControllerActionDescriptor[] routes, Type controller, string route)
    {
        var actions = routes.Where(action => string.Equals(action.AttributeRouteInfo?.Template?.TrimStart('/'),
            route, StringComparison.OrdinalIgnoreCase)).ToArray();
        Assert.All(actions, action => Assert.Equal(controller, action.ControllerTypeInfo.AsType()));
        Assert.Equal(new[] { "DELETE", "GET", "PUT" },
            actions.SelectMany(action => action.ActionConstraints!.OfType<HttpMethodActionConstraint>()
                .SelectMany(constraint => constraint.HttpMethods)).Order());
    }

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
        var png = AvatarPng;
        try
        {
            using var missing = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            using var withoutCsrf = await UploadAvatarAsync(client, path, png, null);
            Assert.Equal(HttpStatusCode.BadRequest, withoutCsrf.StatusCode);
            using var wrongPerson = await UploadAvatarAsync(client, path.Replace(personId.ToString(), outsideRoster.ToString()), png, csrf);
            Assert.Equal(HttpStatusCode.NotFound, wrongPerson.StatusCode);
            using var malformed = await UploadAvatarAsync(client, path, [137, 80, 78, 71], csrf);
            Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
            using var uploaded = await UploadAvatarAsync(client, path, png, csrf);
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
    }

    private static async Task<HttpResponseMessage> UploadAvatarAsync(HttpClient client, string route, byte[] data, string? token)
    {
        using var content = new MultipartFormDataContent();
        using var file = new ByteArrayContent(data);
        file.Headers.ContentType = new("image/png");
        content.Add(file, "file", "avatar.png");
        using var request = new HttpRequestMessage(HttpMethod.Put, route) { Content = content };
        if (token is not null) request.Headers.Add("X-CSRF-TOKEN", token);
        return await client.SendAsync(request);
    }

    [LocalDbExcelFact]
    public async Task CookieScanReusesReceiptAndPrintDoesNotRotateExistingCard()
    {
        await using var fixture = await CheckInApiFixture.StartAsync(services => services.AddSingleton<TimeProvider>(new Clock()));
        Guid sessionId = default, studentId = default, catechistId = default;
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            var year = new NamHoc { TenNamHoc = "Năm thử thẻ", TuNgay = new(2026, 8, 1), DenNgay = new(2027, 7, 31) };
            var lop = new Lop { NamHocId = year.Id, TenLop = "Lớp thử thẻ", PhanNganh = PhanNganh.AuNhi };
            var student = new ThieuNhi { TenThanh = "Maria", HoTenDem = "Nguyễn", Ten = "An", NgaySinh = new(2016, 8, 4) };
            var catechist = new GiaoLyVien { TenThanh = "Maria", HoTenDem = "Nguyễn", Ten = "Bình" };
            var session = new AttendanceSession
            {
                YearId = year.Id, ClassId = lop.Id, ClassName = lop.TenLop, Date = new(2026, 12, 7),
                OpensAtUtc = Now.AddMinutes(-15), ClosesAtUtc = Now.AddMinutes(15),
                StudentAttendanceEnabled = true, CatechistAttendanceEnabled = true, UpdatedAt = Now
            };
            db.AddRange(year, lop, student, catechist, session, new AttendanceRosterEntry
            {
                SessionId = session.Id, PersonId = student.Id, PersonType = AttendancePersonType.Student,
                SaintName = student.TenThanh, FamilyName = student.HoTenDem, GivenName = student.Ten
            }, new AttendanceRosterEntry
            {
                SessionId = session.Id, PersonId = catechist.Id, PersonType = AttendancePersonType.Catechist,
                SaintName = catechist.TenThanh, FamilyName = catechist.HoTenDem, GivenName = catechist.Ten
            });
            await db.SaveChangesAsync();
            (sessionId, studentId, catechistId) = (session.Id, student.Id, catechist.Id);
        });

        var client = fixture.Client;
        var path = $"sessions/{sessionId}/students/check-ins";
        var studentRoute = $"/api/ThieuNhi/sessions/{sessionId}/check-ins";
        var catechistRoute = $"/api/GiaoLyVien/sessions/{sessionId}/check-ins";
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
        var qrRoute = $"/api/Qr/sessions/{sessionId}/cards/Student/{studentId}";
        using var absent = await client.GetAsync($"{Prefix}/{card}");
        Assert.Equal(HttpStatusCode.NotFound, absent.StatusCode);
        using var outOfRoster = await WriteAsync(client, $"/api/Qr/sessions/{sessionId}/cards/Student/{Guid.NewGuid()}", csrf);
        Assert.Equal(HttpStatusCode.NotFound, outOfRoster.StatusCode);

        using var issued = await WriteAsync(client, qrRoute, csrf);
        Assert.Equal(HttpStatusCode.NoContent, issued.StatusCode);
        using var firstPrint = await client.GetAsync($"{Prefix}/{card}");
        Assert.Equal(HttpStatusCode.OK, firstPrint.StatusCode);
        Assert.Equal("image/png", firstPrint.Content.Headers.ContentType?.MediaType);
        Assert.True(firstPrint.Headers.CacheControl?.NoStore);
        var png = await firstPrint.Content.ReadAsByteArrayAsync();
        Assert.Equal(new byte[] { 137, 80, 78, 71 }, png.Take(4));

        using var retryIssue = await WriteAsync(client, card, csrf);
        Assert.Equal(HttpStatusCode.NoContent, retryIssue.StatusCode);
        using var secondPrint = await client.GetAsync(qrRoute);
        Assert.Equal(HttpStatusCode.OK, secondPrint.StatusCode);
        Assert.Equal(png, await secondPrint.Content.ReadAsByteArrayAsync());

        var credential = "";
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            credential = await db.PersonQrCodes.Where(x => x.ThieuNhiId == studentId).Select(x => x.Code).SingleAsync();
        });
        using var scan = await WriteAsync(client, studentRoute, csrf, input with { credential = credential });
        Assert.Equal(HttpStatusCode.OK, scan.StatusCode);
        using var recorded = await CheckInApiFixture.ReadJson(scan);
        Assert.Equal("Created", recorded.RootElement.GetProperty("resultCode").GetString());
        Assert.Equal(studentId, recorded.RootElement.GetProperty("studentId").GetGuid());

        using var replay = await WriteAsync(client, path, csrf, input with { credential = credential });
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        using var repeated = await CheckInApiFixture.ReadJson(replay);
        Assert.Equal(recorded.RootElement.GetRawText(), repeated.RootElement.GetRawText());

        using var catechistCard = await WriteAsync(client, $"/api/Qr/sessions/{sessionId}/cards/Catechist/{catechistId}", csrf);
        Assert.Equal(HttpStatusCode.NoContent, catechistCard.StatusCode);
        var catechistCredential = "";
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            catechistCredential = await db.PersonQrCodes.Where(x => x.GiaoLyVienId == catechistId).Select(x => x.Code).SingleAsync();
        });
        var catechistInput = input with { credential = catechistCredential, clientRequestId = "ops-printed-card-002" };
        using var catechistScan = await WriteAsync(client, catechistRoute, csrf, catechistInput);
        Assert.Equal(HttpStatusCode.OK, catechistScan.StatusCode);
        using var catechistRecorded = await CheckInApiFixture.ReadJson(catechistScan);
        Assert.Equal("Created", catechistRecorded.RootElement.GetProperty("resultCode").GetString());
        Assert.Equal(catechistId, catechistRecorded.RootElement.GetProperty("studentId").GetGuid());
        using var catechistReplay = await WriteAsync(client, $"sessions/{sessionId}/catechists/check-ins", csrf, catechistInput);
        Assert.Equal(HttpStatusCode.OK, catechistReplay.StatusCode);
        using var catechistRepeated = await CheckInApiFixture.ReadJson(catechistReplay);
        Assert.Equal(catechistRecorded.RootElement.GetRawText(), catechistRepeated.RootElement.GetRawText());

        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            Assert.Equal(2, await db.AttendanceRecords.CountAsync());
            Assert.Equal(2, await db.AttendanceReceipts.CountAsync());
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
        using var request = new HttpRequestMessage(HttpMethod.Post, path.StartsWith('/') ? path : $"{Prefix}/{path}");
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    private sealed class Clock : TimeProvider { public override DateTimeOffset GetUtcNow() => Now; }
}
