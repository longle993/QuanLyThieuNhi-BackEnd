using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Persistence;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class CheckInAndroidAttendanceTests
{
    private static readonly DateTimeOffset Opens = new(2026, 12, 3, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Date = new(2026, 12, 3);
    private const string StudentCredential = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string TeacherCredential = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
    private const string ForeignCredential = "cccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccc";

    [LocalDbExcelFact]
    public async Task ManagementCreatesTwoDailySessionsAndFreezesBothRostersWhenOpen()
    {
        var clock = new TestClock(Opens.AddHours(-1));
        await using var fixture = await StartAsync(clock);
        var catalog = await SeedAsync(fixture);
        await AdminLoginAsync(fixture);
        var first = await CreateWithAssignmentAsync(fixture, catalog, Opens, Opens.AddMinutes(45));
        using var duplicate = await CreateAsync(fixture, catalog, Opens, Opens.AddMinutes(45));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var second = await CreateSessionAsync(fixture, catalog, Opens.AddHours(1), Opens.AddHours(2));
        Assert.NotEqual(first, second);
        var bearer = await BearerAsync(fixture);
        clock.Now = Opens;
        using var sessions = await fixture.SendAuthenticatedAsync(HttpMethod.Get,
            $"api/v1/attendance-sessions?yearId={catalog.Year}&classId={catalog.Class}&from={Date:yyyy-MM-dd}&until={Date:yyyy-MM-dd}", bearer);
        Assert.Equal(HttpStatusCode.OK, sessions.StatusCode);
        using var list = await CheckInApiFixture.ReadJson(sessions);
        var summaries = list.RootElement.GetProperty("items").EnumerateArray().ToDictionary(row => row.GetProperty("id").GetGuid());
        Assert.Equal(2, summaries.Count);
        Assert.Equal(catalog.Class, summaries[first].GetProperty("classRoomId").GetGuid());
        Assert.Equal("Lớp A", summaries[first].GetProperty("className").GetString());
        Assert.Equal("2026-12-03", summaries[first].GetProperty("date").GetString());
        Assert.Equal(Opens, summaries[first].GetProperty("opensAtUtc").GetDateTimeOffset());
        Assert.Equal("Open", summaries[first].GetProperty("status").GetString());
        Assert.True(summaries[first].GetProperty("studentAttendanceEnabled").GetBoolean());
        Assert.True(summaries[first].GetProperty("catechistAttendanceEnabled").GetBoolean());
        Assert.False(summaries[first].GetProperty("cancelled").GetBoolean());

        await fixture.RunInScopeAsync(async services =>
        {
            var context = services.GetRequiredService<AppDbContext>();
            var enrollment = await context.GhiDanhs.SingleAsync(row => row.ThieuNhiId == catalog.Student);
            var destination = await context.Lops.SingleAsync(row => row.Id == catalog.OtherClass);
            enrollment.MoveTo(destination, clock.Now.UtcDateTime);
            await context.SaveChangesAsync();
        });
        using var sync = await fixture.Client.PostAsync($"api/v1/admin/attendance-sessions/{first}/sync-roster", null);
        Assert.Equal(HttpStatusCode.Conflict, sync.StatusCode);

        using var students = await GetAsync(fixture, bearer, first, "roster");
        var student = Assert.Single(students.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal(catalog.Student, student.GetProperty("studentId").GetGuid());
        Assert.False(student.GetProperty("present").GetBoolean());
        Assert.Equal(JsonValueKind.Null, student.GetProperty("recordId").ValueKind);
        using var catechists = await GetAsync(fixture, bearer, first, "catechists");
        var catechist = Assert.Single(catechists.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal(catalog.Teacher, catechist.GetProperty("id").GetGuid());
        Assert.Equal(JsonValueKind.Null, catechist.GetProperty("record").ValueKind);
    }

    [LocalDbExcelFact]
    public async Task NativeQrConcurrentScansReplayAfterCloseAndReflectInBothRosters()
    {
        var clock = new TestClock(Opens.AddHours(-1));
        await using var fixture = await StartAsync(clock);
        var catalog = await SeedAsync(fixture);
        await AdminLoginAsync(fixture);
        var session = await CreateWithAssignmentAsync(fixture, catalog, Opens, Opens.AddMinutes(45));
        var bearer = await BearerAsync(fixture);
        await ExpectCheckInFailure(fixture, bearer, session, "students", StudentCredential, HttpStatusCode.Conflict, "SESSION_CLOSED");
        clock.Now = Opens;
        await ExpectCheckInFailure(fixture, bearer, session, "students", TeacherCredential, HttpStatusCode.BadRequest, "WRONG_CARD_TYPE");
        await ExpectCheckInFailure(fixture, bearer, session, "students", ForeignCredential, HttpStatusCode.Conflict, "WRONG_CLASS");

        var scans = await Task.WhenAll(ScanAsync(fixture, bearer, session, "students", StudentCredential, "parallel-001"),
            ScanAsync(fixture, bearer, session, "students", StudentCredential, "parallel-002"));
        try
        {
            Assert.All(scans, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
            using var left = await CheckInApiFixture.ReadJson(scans[0]);
            using var right = await CheckInApiFixture.ReadJson(scans[1]);
            var leftRecord = left.RootElement;
            var rightRecord = right.RootElement;
            Assert.Equal(new[] { "AlreadyCheckedIn", "Created" },
                new[] { leftRecord.GetProperty("resultCode").GetString(), rightRecord.GetProperty("resultCode").GetString() }.Order());
            Assert.Equal(leftRecord.GetProperty("attendanceRecordId").GetGuid(), rightRecord.GetProperty("attendanceRecordId").GetGuid());
            Assert.Equal(catalog.Student, leftRecord.GetProperty("studentId").GetGuid());
            Assert.Equal("Student", leftRecord.GetProperty("personType").GetString());
            Assert.True(leftRecord.GetProperty("present").GetBoolean());
            Assert.Equal(Opens, leftRecord.GetProperty("recordedAtUtc").GetDateTimeOffset());
            Assert.Equal(Opens, rightRecord.GetProperty("recordedAtUtc").GetDateTimeOffset());
            Assert.NotEqual(Guid.Empty, leftRecord.GetProperty("version").GetGuid());

            using var teacherScan = await ScanAsync(fixture, bearer, session, "catechists", TeacherCredential, "teacher-001", "Barcode");
            Assert.Equal(HttpStatusCode.OK, teacherScan.StatusCode);
            using var teacher = await CheckInApiFixture.ReadJson(teacherScan);
            Assert.Equal("Catechist", teacher.RootElement.GetProperty("personType").GetString());
            Assert.Equal(catalog.Teacher, teacher.RootElement.GetProperty("studentId").GetGuid());
            Assert.Equal("Created", teacher.RootElement.GetProperty("resultCode").GetString());

            using var roster = await GetAsync(fixture, bearer, session, "roster");
            var student = Assert.Single(roster.RootElement.GetProperty("items").EnumerateArray());
            Assert.True(student.GetProperty("present").GetBoolean());
            Assert.Equal(leftRecord.GetProperty("attendanceRecordId").GetGuid(), student.GetProperty("recordId").GetGuid());
            using var catechists = await GetAsync(fixture, bearer, session, "catechists");
            var catechist = Assert.Single(catechists.RootElement.GetProperty("items").EnumerateArray());
            Assert.Equal(Opens, catechist.GetProperty("record").GetProperty("checkedInAtUtc").GetDateTimeOffset());

            clock.Now = Opens.AddMinutes(45);
            using var replay = await ScanAsync(fixture, bearer, session, "students", StudentCredential, "parallel-001");
            Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
            using var replayData = await CheckInApiFixture.ReadJson(replay);
            Assert.Equal(leftRecord.GetRawText(), replayData.RootElement.GetRawText());
            using var conflict = await ScanAsync(fixture, bearer, session, "students", StudentCredential, "parallel-001", "Barcode");
            Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
            using var conflictData = await CheckInApiFixture.ReadJson(conflict);
            Assert.Equal("IDEMPOTENCY_CONFLICT", conflictData.RootElement.GetProperty("code").GetString());
            await ExpectCheckInFailure(fixture, bearer, session, "students", StudentCredential, HttpStatusCode.Conflict, "SESSION_CLOSED");
        }
        finally
        {
            foreach (var scan in scans) scan.Dispose();
        }
    }

    [LocalDbExcelFact]
    public async Task DisabledGroupAndCancelledSessionDoNotCreateAttendance()
    {
        var clock = new TestClock(Opens.AddHours(-1));
        await using var fixture = await StartAsync(clock);
        var catalog = await SeedAsync(fixture);
        await AdminLoginAsync(fixture);
        var disabled = await CreateWithAssignmentAsync(fixture, catalog, Opens, Opens.AddMinutes(45), studentEnabled: false);
        var cancelled = await CreateSessionAsync(fixture, catalog, Opens, Opens.AddHours(1));
        using var cancellation = await fixture.Client.PostAsync($"api/v1/admin/attendance-sessions/{cancelled}/cancel", null);
        Assert.Equal(HttpStatusCode.NoContent, cancellation.StatusCode);
        var bearer = await BearerAsync(fixture);
        clock.Now = Opens;
        await ExpectCheckInFailure(fixture, bearer, disabled, "students", StudentCredential,
            HttpStatusCode.Conflict, "STUDENT_ATTENDANCE_DISABLED");
        await ExpectCheckInFailure(fixture, bearer, cancelled, "students", StudentCredential,
            HttpStatusCode.Conflict, "SESSION_CLOSED");
        foreach (var session in new[] { disabled, cancelled })
        {
            using var roster = await GetAsync(fixture, bearer, session, "roster");
            var student = Assert.Single(roster.RootElement.GetProperty("items").EnumerateArray());
            Assert.False(student.GetProperty("present").GetBoolean());
            Assert.Equal(JsonValueKind.Null, student.GetProperty("recordId").ValueKind);
        }
    }

    private static async Task ExpectCheckInFailure(CheckInApiFixture fixture, string bearer, Guid session, string group,
        string credential, HttpStatusCode status, string code)
    {
        using var response = await ScanAsync(fixture, bearer, session, group, credential, Guid.NewGuid().ToString("N"));
        Assert.Equal(status, response.StatusCode);
        using var document = await CheckInApiFixture.ReadJson(response);
        Assert.Equal(code, document.RootElement.GetProperty("code").GetString());
    }

    private static Task<HttpResponseMessage> ScanAsync(CheckInApiFixture fixture, string bearer, Guid session, string group,
        string credential, string clientRequestId, string method = "QR") =>
        fixture.SendAuthenticatedAsync(HttpMethod.Post, $"api/v1/attendance-sessions/{session}/{group}/check-ins", bearer,
            new { credential, clientRequestId, method });

    private static async Task<JsonDocument> GetAsync(CheckInApiFixture fixture, string bearer, Guid session, string endpoint)
    {
        using var response = await fixture.SendAuthenticatedAsync(HttpMethod.Get, $"api/v1/attendance-sessions/{session}/{endpoint}", bearer);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await CheckInApiFixture.ReadJson(response);
    }

    private static async Task AdminLoginAsync(CheckInApiFixture fixture)
    {
        using var login = await fixture.Client.PostAsJsonAsync("api/Auth/login",
            new { userName = CheckInApiFixture.UserName, password = CheckInApiFixture.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    private static async Task<string> BearerAsync(CheckInApiFixture fixture)
    {
        using var login = await fixture.LoginAsync();
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var token = await CheckInApiFixture.ReadJson(login);
        return token.RootElement.GetProperty("accessToken").GetString()!;
    }

    private static async Task<Guid> CreateWithAssignmentAsync(CheckInApiFixture fixture, Catalog catalog, DateTimeOffset opens,
        DateTimeOffset closes, bool studentEnabled = true)
    {
        using var assignment = await fixture.Client.PostAsJsonAsync("api/v1/admin/catechist-assignments",
            new { yearId = catalog.Year, classId = catalog.Class, catechistId = catalog.Teacher,
                fromDate = Date.AddDays(-1), untilDate = Date.AddDays(1) });
        Assert.Equal(HttpStatusCode.Created, assignment.StatusCode);
        return await CreateSessionAsync(fixture, catalog, opens, closes, studentEnabled);
    }

    private static async Task<Guid> CreateSessionAsync(CheckInApiFixture fixture, Catalog catalog, DateTimeOffset opens,
        DateTimeOffset closes, bool studentEnabled = true)
    {
        using var response = await CreateAsync(fixture, catalog, opens, closes, studentEnabled);
        Assert.True(response.StatusCode == HttpStatusCode.Created, $"{response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        Assert.NotNull(response.Headers.Location);
        using var body = await CheckInApiFixture.ReadJson(response);
        return body.RootElement.GetProperty("id").GetGuid();
    }

    private static Task<HttpResponseMessage> CreateAsync(CheckInApiFixture fixture, Catalog catalog, DateTimeOffset opens,
        DateTimeOffset closes, bool studentEnabled = true) =>
        fixture.Client.PostAsJsonAsync("api/v1/admin/attendance-sessions",
            new { yearId = catalog.Year, classId = catalog.Class, date = Date, opensAtUtc = opens, closesAtUtc = closes,
                studentAttendanceEnabled = studentEnabled, catechistAttendanceEnabled = true });

    private static async Task<Catalog> SeedAsync(CheckInApiFixture fixture)
    {
        var year = new NamHoc { TenNamHoc = "2026", TuNgay = new(2026, 1, 1), DenNgay = new(2026, 12, 31) };
        var lop = new Lop { NamHocId = year.Id, TenLop = "Lớp A", PhanNganh = PhanNganh.AuNhi };
        var other = new Lop { NamHocId = year.Id, TenLop = "Lớp B", PhanNganh = PhanNganh.AuNhi };
        var student = new ThieuNhi { TenThanh = "Maria", HoTenDem = "Nguyễn", Ten = "An", NgaySinh = new(2016, 8, 4) };
        var foreign = new ThieuNhi { TenThanh = "Anna", HoTenDem = "Lê", Ten = "Duyên", NgaySinh = new(2016, 9, 2) };
        var teacher = new GiaoLyVien { TenThanh = "Giuse", HoTenDem = "Nguyễn", Ten = "Bình", NgaySinh = new(1996, 7, 5) };
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            db.AddRange(year, lop, other, student, foreign, teacher,
                GhiDanh.Create(student.Id, lop, Opens.UtcDateTime), GhiDanh.Create(foreign.Id, other, Opens.UtcDateTime),
                new PersonQrCode { Code = StudentCredential, ThieuNhiId = student.Id },
                new PersonQrCode { Code = TeacherCredential, GiaoLyVienId = teacher.Id },
                new PersonQrCode { Code = ForeignCredential, ThieuNhiId = foreign.Id });
            await db.SaveChangesAsync();
        });
        return new(year.Id, lop.Id, other.Id, student.Id, teacher.Id);
    }

    private static Task<CheckInApiFixture> StartAsync(TestClock clock) =>
        CheckInApiFixture.StartAsync(services => services.AddSingleton<TimeProvider>(clock));

    private sealed record Catalog(Guid Year, Guid Class, Guid OtherClass, Guid Student, Guid Teacher);

    private sealed class TestClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
