using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Domain.Entities.Authorization;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Persistence;
using QuanLyThieuNhi.Persistence.Identity;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class CheckInOpsReportTests
{
    private const string Api = "api/checkin-ops";
    private static readonly DateOnly FirstDate = new(2026, 12, 7);
    private static readonly DateOnly LastDate = FirstDate.AddDays(2);
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 5, 0, 0, TimeSpan.Zero);

    [LocalDbExcelFact]
    public async Task DashboardLayoutSavedUnderCurrentAccountWithCsrf()
    {
        await using var fixture = await StartAsync();
        using var anonymous = await fixture.Client.GetAsync("/api/Dashboard/layout");
        await RequireStatus(anonymous, HttpStatusCode.Unauthorized);
        var csrf = await LoginAsync(fixture.Client);
        using var blocked = await fixture.Client.PutAsJsonAsync("/api/Dashboard/layout", new { widgets = new[] { "shortcuts" } });
        await RequireStatus(blocked, HttpStatusCode.BadRequest);
        using var saved = await WriteAsync(fixture.Client, HttpMethod.Put, "/api/Dashboard/layout", csrf,
            new { widgets = new[] { "shortcuts", "summary" } });
        await RequireStatus(saved, HttpStatusCode.OK);
        using var read = await fixture.Client.GetAsync($"{Api}/dashboard-layout");
        await RequireStatus(read, HttpStatusCode.OK);
        using var json = await CheckInApiFixture.ReadJson(read);
        Assert.Equal(new[] { "shortcuts", "summary" }, json.RootElement.GetProperty("widgets").EnumerateArray().Select(value => value.GetString()));
    }

    [LocalDbExcelFact]
    public async Task PersonalHistorySeparatesPersonTypesAndShowsCorrectedAbsence()
    {
        await using var fixture = await StartAsync();
        var data = await SeedAsync(fixture);
        await LoginAsync(fixture.Client);
        using var response = await fixture.Client.GetAsync(Report("history", data.Year) +
            $"&personId={data.SharedId:D}&personType=Student");
        await RequireStatus(response, HttpStatusCode.OK);
        using var result = await CheckInApiFixture.ReadJson(response);
        var rows = result.RootElement.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(2, rows.Length);
        Assert.Equal(1, rows.Count(row => row.GetProperty("present").GetBoolean()));
        Assert.Contains(rows, row => row.GetProperty("sessionId").GetGuid() == data.FirstSession);

        var prefixed = Report("history", data.Year).Replace("?yearId=", "?input.yearId=", StringComparison.Ordinal)
            .Replace("&fromDate=", "&input.fromDate=", StringComparison.Ordinal)
            .Replace("&untilDate=", "&input.untilDate=", StringComparison.Ordinal);
        using var legacy = await fixture.Client.GetAsync(prefixed + $"&personId={data.SharedId:D}&input.personType=Student");
        await RequireStatus(legacy, HttpStatusCode.OK);
        Assert.Equal(result.RootElement.GetRawText(), await legacy.Content.ReadAsStringAsync());
    }

    [LocalDbExcelFact]
    public async Task AttendanceCountsOnlyClosedEligibleSnapshots_GroupsByTypeAndTotalsBeforePaging()
    {
        await using var fixture = await StartAsync();
        var data = await SeedAsync(fixture);
        await LoginAsync(fixture.Client);
        var route = Report("attendance", data.Year);
        using var response = await fixture.Client.GetAsync(route + "&pageSize=1&page=2");
        await RequireStatus(response, HttpStatusCode.OK);
        using var paged = await CheckInApiFixture.ReadJson(response);
        var result = paged.RootElement;
        Assert.Equal(4, Number(result, "total"));
        Assert.Equal(2, Number(result, "page"));
        Assert.Equal(1, Number(result, "pageSize"));
        Assert.Equal(7, Number(result, "expected"));
        Assert.Equal(4, Number(result, "present"));
        Assert.Equal(3, Number(result, "absent"));
        Assert.Single(result.GetProperty("items").EnumerateArray());

        using var allResponse = await fixture.Client.GetAsync(route);
        await RequireStatus(allResponse, HttpStatusCode.OK);
        using var all = await CheckInApiFixture.ReadJson(allResponse);
        var rows = all.RootElement.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(rows[1].GetProperty("personId").GetGuid(),
            result.GetProperty("items")[0].GetProperty("personId").GetGuid());
        var shared = rows.Where(row => row.GetProperty("personId").GetGuid() == data.SharedId).ToArray();
        Assert.Equal(2, shared.Length);
        var student = Assert.Single(shared, row => row.GetProperty("personType").GetString() == "Student");
        Assert.Equal("Nguyễn An mới", student.GetProperty("fullName").GetString());
        Assert.Equal("Anna", student.GetProperty("saintName").GetString());
        Assert.Equal(2, Number(student, "expected"));
        Assert.Equal(1, Number(student, "present"));
        Assert.Equal(1, Number(student, "absent"));
        Assert.All(rows, row => Assert.Equal(Number(row, "expected"), Number(row, "present") + Number(row, "absent")));
    }

    [LocalDbExcelFact]
    public async Task TimingCeilsFractionalMinutes_UsesCurrentCorrection_AndKeepsBothViolationsWhenFiltered()
    {
        await using var fixture = await StartAsync();
        var data = await SeedAsync(fixture);
        var csrf = await LoginAsync(fixture.Client);
        var route = Report("timing", data.Year);
        using var initialResponse = await fixture.Client.GetAsync(route + "&pageSize=1");
        await RequireStatus(initialResponse, HttpStatusCode.OK);
        using var initial = await CheckInApiFixture.ReadJson(initialResponse);
        var overall = initial.RootElement;
        Assert.Equal(2, Number(overall, "total"));
        Assert.Equal(2, Number(overall, "totalLateMinutes"));
        Assert.Equal(4, Number(overall, "totalEarlyMinutes"));
        Assert.Single(overall.GetProperty("items").EnumerateArray());

        using var lateOnly = await fixture.Client.GetAsync(route + "&violation=late");
        await RequireStatus(lateOnly, HttpStatusCode.OK);
        using var late = await CheckInApiFixture.ReadJson(lateOnly);
        var row = Assert.Single(late.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal(data.FirstSession, row.GetProperty("sessionId").GetGuid());
        Assert.Equal("Lớp A trong lịch sử", row.GetProperty("className").GetString());
        Assert.Equal(data.SharedId, row.GetProperty("personId").GetGuid());
        Assert.Equal("Student", row.GetProperty("personType").GetString());
        Assert.Equal(2, Number(row, "lateMinutes"));
        Assert.Equal(1, Number(row, "earlyMinutes"));
        Assert.Equal(1, Number(late.RootElement, "totalEarlyMinutes"));
        Assert.False(row.GetProperty("adjusted").GetBoolean());

        using var correction = await WriteAsync(fixture.Client, HttpMethod.Put,
            $"sessions/{data.FirstSession}/corrections/Student/{data.SharedId}", csrf,
            new { present = true, checkedInAtUtc = At(FirstDate, 1), checkedOutAtUtc = At(FirstDate, 2).AddSeconds(-1),
                expectedVersion = data.FirstVersion, reason = "Xác nhận giờ vào đúng giờ" });
        await RequireStatus(correction, HttpStatusCode.OK);
        using var after = await fixture.Client.GetAsync(route + "&violation=early&personType=Student");
        await RequireStatus(after, HttpStatusCode.OK);
        using var adjusted = await CheckInApiFixture.ReadJson(after);
        var changed = Assert.Single(adjusted.RootElement.GetProperty("items").EnumerateArray());
        Assert.True(changed.GetProperty("adjusted").GetBoolean());
        Assert.Equal(0, Number(changed, "lateMinutes"));
        Assert.Equal(1, Number(changed, "earlyMinutes"));
        Assert.Equal(At(FirstDate, 1), changed.GetProperty("inAtUtc").GetDateTimeOffset());
        Assert.Equal(At(FirstDate, 2).AddSeconds(-1), changed.GetProperty("outAtUtc").GetDateTimeOffset());
    }

    [LocalDbExcelFact]
    public async Task ScopedReportsExcludeOtherClassesAndOutOfAssignmentDatesBeforeCounts()
    {
        await using var fixture = await StartAsync();
        var data = await SeedAsync(fixture);
        const string email = "scoped-report@example.test";
        await AddScopedUserAsync(fixture, data, email, report: true);
        await LoginAsync(fixture.Client, email);
        var route = Report("attendance", data.Year);
        using var eligible = await fixture.Client.GetAsync(route);
        await RequireStatus(eligible, HttpStatusCode.OK);
        using var report = await CheckInApiFixture.ReadJson(eligible);
        Assert.Equal(3, Number(report.RootElement, "expected"));
        Assert.Equal(2, Number(report.RootElement, "present"));
        Assert.Equal(1, Number(report.RootElement, "absent"));
        Assert.Equal(3, Number(report.RootElement, "total"));
        using var forbidden = await fixture.Client.GetAsync(route + $"&classId={data.ClassB}");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        using var dateDenied = await fixture.Client.GetAsync(Report("timing", data.Year, FirstDate.AddDays(1), LastDate) + $"&classId={data.ClassA}");
        Assert.Equal(HttpStatusCode.Forbidden, dateDenied.StatusCode);
    }

    [LocalDbExcelFact]
    public async Task ReportsRequireCookieAndReportGrant_AndRejectInvalidQuery()
    {
        await using var fixture = await StartAsync();
        var data = await SeedAsync(fixture);
        var route = Report("attendance", data.Year);
        var shortRoute = route.Replace($"{Api}/reports", "/api/BaoCaoDiemDanh", StringComparison.Ordinal);
        using var anonymous = await fixture.Client.GetAsync(route);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using var shortAnonymous = await fixture.Client.GetAsync(shortRoute);
        Assert.Equal(HttpStatusCode.Unauthorized, shortAnonymous.StatusCode);

        const string viewer = "viewer-report@example.test";
        await AddScopedUserAsync(fixture, data, viewer, report: false);
        var scopedCsrf = await LoginAsync(fixture.Client, viewer);
        using var denied = await fixture.Client.GetAsync(route);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using var shortDenied = await fixture.Client.GetAsync(shortRoute);
        Assert.Equal(HttpStatusCode.Forbidden, shortDenied.StatusCode);
        using var logout = await WriteAsync(fixture.Client, HttpMethod.Post, "auth/logout", scopedCsrf);
        await RequireStatus(logout, HttpStatusCode.OK);
        await LoginAsync(fixture.Client);

        using var report = await fixture.Client.GetAsync(route);
        using var shortReport = await fixture.Client.GetAsync(shortRoute);
        await RequireStatus(report, HttpStatusCode.OK);
        await RequireStatus(shortReport, HttpStatusCode.OK);
        using var reportBody = await CheckInApiFixture.ReadJson(report);
        using var shortReportBody = await CheckInApiFixture.ReadJson(shortReport);
        Assert.Equal(reportBody.RootElement.GetRawText(), shortReportBody.RootElement.GetRawText());

        using var badPageSize = await fixture.Client.GetAsync(route + "&pageSize=201");
        Assert.Equal(HttpStatusCode.BadRequest, badPageSize.StatusCode);
        using var shortBadPageSize = await fixture.Client.GetAsync(shortRoute + "&pageSize=201");
        Assert.Equal(HttpStatusCode.BadRequest, shortBadPageSize.StatusCode);
        using var badPageSizeBody = await CheckInApiFixture.ReadJson(badPageSize);
        using var shortBadPageSizeBody = await CheckInApiFixture.ReadJson(shortBadPageSize);
        Assert.Equal("VALIDATION_ERROR", badPageSizeBody.RootElement.GetProperty("code").GetString());
        Assert.Equal(badPageSizeBody.RootElement.GetRawText(), shortBadPageSizeBody.RootElement.GetRawText());
        using var badYear = await fixture.Client.GetAsync($"/{Api}/reports/attendance?yearId=invalid");
        using var shortBadYear = await fixture.Client.GetAsync("/api/BaoCaoDiemDanh/attendance?yearId=invalid");
        Assert.Equal(HttpStatusCode.BadRequest, badYear.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, shortBadYear.StatusCode);
        using var badYearBody = await CheckInApiFixture.ReadJson(badYear);
        using var shortBadYearBody = await CheckInApiFixture.ReadJson(shortBadYear);
        Assert.Equal("VALIDATION_ERROR", badYearBody.RootElement.GetProperty("code").GetString());
        Assert.Equal(badYearBody.RootElement.GetRawText(), shortBadYearBody.RootElement.GetRawText());
        using var badType = await fixture.Client.GetAsync(route + "&personType=0");
        Assert.Equal(HttpStatusCode.BadRequest, badType.StatusCode);
        using var tooManyDays = await fixture.Client.GetAsync(Report("attendance", data.Year, new(2026, 8, 1), new(2026, 11, 2)));
        Assert.Equal(HttpStatusCode.BadRequest, tooManyDays.StatusCode);
        using var invalidViolation = await fixture.Client.GetAsync(Report("timing", data.Year) + "&violation=neither");
        Assert.Equal(HttpStatusCode.BadRequest, invalidViolation.StatusCode);
        using var missingYear = await fixture.Client.GetAsync(Report("attendance", Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.NotFound, missingYear.StatusCode);
    }

    private static Task<CheckInApiFixture> StartAsync() =>
        CheckInApiFixture.StartAsync(services => services.AddSingleton<TimeProvider>(new ReportClock()));

    private static async Task<Seeded> SeedAsync(CheckInApiFixture fixture)
    {
        var year = new NamHoc { TenNamHoc = "Năm thử báo cáo", TuNgay = new(2026, 8, 1), DenNgay = new(2027, 7, 31) };
        var classA = new Lop { NamHocId = year.Id, TenLop = "Lớp A hiện tại", PhanNganh = PhanNganh.AuNhi };
        var classB = new Lop { NamHocId = year.Id, TenLop = "Lớp B hiện tại", PhanNganh = PhanNganh.AuNhi };
        var shared = new ThieuNhi { Ten = "Tên hồ sơ hiện tại" };
        var second = new ThieuNhi { Ten = "Bình" };
        var teacher = new GiaoLyVien { Id = shared.Id, Ten = "Bảo" };
        var secondTeacher = new GiaoLyVien { Ten = "Chi" };
        var first = Session(classA, FirstDate, 1, 2);
        var transfer = Session(classB, FirstDate.AddDays(1), 1, 2);
        var laterInClass = Session(classA, FirstDate.AddDays(1), 1, 2);
        var cancelled = Session(classA, LastDate, 1, 2, cancelled: true);
        var opened = Session(classA, LastDate, 4, 6);
        var exact = Session(classA, LastDate, 3, 5, students: false);

        var late = Record(first, Student(first, shared.Id, "An cũ"), true,
            first.OpensAtUtc.AddSeconds(61), first.ClosesAtUtc.AddSeconds(-1));
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            db.AddRange(year, classA, classB, shared, second, teacher, secondTeacher,
                GhiDanh.Create(shared.Id, classB, Now.UtcDateTime),
                first, transfer, laterInClass, cancelled, opened, exact,
                Student(first, shared.Id, "An cũ"),
                Student(first, second.Id, "Bình"),
                Catechist(first, teacher.Id, "Bảo"),
                Student(transfer, shared.Id, "An mới", "Anna"),
                Catechist(transfer, secondTeacher.Id, "Chi"),
                Student(laterInClass, second.Id, "Bình"),
                Student(cancelled, shared.Id, "Bị hủy"),
                Student(opened, shared.Id, "Chưa đóng"),
                Student(exact, shared.Id, "Nhóm tắt"),
                Catechist(exact, teacher.Id, "Bảo"),
                late,
                Record(first, Catechist(first, teacher.Id, "Bảo"), true, first.OpensAtUtc, null),
                Record(transfer, Student(transfer, shared.Id, "An mới"), false, null, null),
                Record(transfer, Catechist(transfer, secondTeacher.Id, "Chi"), true, transfer.OpensAtUtc,
                    transfer.ClosesAtUtc.AddSeconds(-121)),
                Record(laterInClass, Student(laterInClass, second.Id, "Bình"), true, laterInClass.OpensAtUtc, null));
            await db.SaveChangesAsync();
        });
        return new(year.Id, classA.Id, classB.Id, shared.Id, first.Id, late.Version, teacher.Id);

        AttendanceSession Session(Lop lop, DateOnly date, int opens, int closes, bool cancelled = false, bool students = true) =>
            new()
            {
                YearId = year.Id, ClassId = lop.Id, ClassName = lop.Id == classA.Id ? "Lớp A trong lịch sử" : "Lớp B trong lịch sử",
                Date = date, OpensAtUtc = At(date, opens), ClosesAtUtc = At(date, closes), Cancelled = cancelled,
                StudentAttendanceEnabled = students, CatechistAttendanceEnabled = true, UpdatedAt = Now
            };
    }

    private static Task AddScopedUserAsync(CheckInApiFixture fixture, Seeded data, string email, bool report) =>
        fixture.RunInScopeAsync(async services =>
        {
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();
            var db = services.GetRequiredService<AppDbContext>();
            var roles = services.GetRequiredService<RoleManager<Role>>();
            var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, GiaoLyVienId = data.Teacher };
            Assert.True((await users.CreateAsync(user, CheckInApiFixture.Password)).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, AppRoles.User)).Succeeded);
            var role = await roles.FindByNameAsync(AppRoles.User);
            Assert.NotNull(role);
            db.Permissions.Add(new Permission { RoleId = role.Id, FunctionId = "BUOI_DIEM_DANH", ActionId = "MANAGE_VIEW" });
            if (report && await db.ActionInFunctions.AnyAsync(link => link.FunctionId == "BUOI_DIEM_DANH" && link.ActionId == "REPORT"))
                db.Permissions.Add(new Permission { RoleId = role.Id, FunctionId = "BUOI_DIEM_DANH", ActionId = "REPORT" });
            db.CatechistAssignments.Add(new CatechistAssignment
            {
                YearId = data.Year, ClassId = data.ClassA, CatechistId = data.Teacher,
                FromDate = FirstDate, UntilDate = FirstDate.AddDays(1)
            });
            await db.SaveChangesAsync();
        });

    private static AttendanceRosterEntry Student(AttendanceSession session, Guid person, string given, string saint = "Maria") =>
        new() { SessionId = session.Id, PersonType = AttendancePersonType.Student, PersonId = person, GivenName = given, FamilyName = "Nguyễn", SaintName = saint };
    private static AttendanceRosterEntry Catechist(AttendanceSession session, Guid person, string given) =>
        new() { SessionId = session.Id, PersonType = AttendancePersonType.Catechist, PersonId = person, GivenName = given, FamilyName = "Trần", SaintName = "Giuse" };
    private static AttendanceRecord Record(AttendanceSession session, AttendanceRosterEntry person, bool present,
        DateTimeOffset? entered, DateTimeOffset? exited) =>
        new()
        {
            SessionId = session.Id, PersonType = person.PersonType, PersonId = person.PersonId, Present = present,
            CheckedInAtUtc = entered, CheckedOutAtUtc = exited, RecordedAtUtc = entered ?? session.OpensAtUtc, UpdatedAtUtc = session.OpensAtUtc
        };

    private static int Number(JsonElement element, string name) => element.GetProperty(name).GetInt32();
    private static DateTimeOffset At(DateOnly date, int hour) => new(date.ToDateTime(new(hour, 0), DateTimeKind.Utc));
    private static string Report(string kind, Guid year, DateOnly? from = null, DateOnly? until = null) =>
        $"{Api}/reports/{kind}?yearId={year}&fromDate={from ?? FirstDate:yyyy-MM-dd}&untilDate={until ?? LastDate:yyyy-MM-dd}";
    private static async Task<string> LoginAsync(HttpClient client, string email = CheckInApiFixture.Email)
    {
        var token = await CsrfAsync(client);
        using var response = await WriteAsync(client, HttpMethod.Post, "auth/login", token,
            new { email, password = CheckInApiFixture.Password });
        await RequireStatus(response, HttpStatusCode.OK);
        return await CsrfAsync(client);
    }

    private static async Task<string> CsrfAsync(HttpClient client)
    {
        using var response = await client.GetAsync($"{Api}/auth/csrf");
        await RequireStatus(response, HttpStatusCode.OK);
        using var body = await CheckInApiFixture.ReadJson(response);
        return body.RootElement.GetProperty("requestToken").GetString()!;
    }

    private static async Task<HttpResponseMessage> WriteAsync(HttpClient client, HttpMethod method, string route, string token, object? body = null)
    {
        using var request = new HttpRequestMessage(method, route.StartsWith('/') ? route : $"{Api}/{route}");
        request.Headers.Add("X-CSRF-TOKEN", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    private static async Task RequireStatus(HttpResponseMessage response, HttpStatusCode status)
    {
        if (response.StatusCode != status)
            Assert.Fail($"{response.RequestMessage?.RequestUri}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }

    private sealed record Seeded(Guid Year, Guid ClassA, Guid ClassB, Guid SharedId, Guid FirstSession, Guid FirstVersion, Guid Teacher);
    private sealed class ReportClock : TimeProvider { public override DateTimeOffset GetUtcNow() => Now; }
}
