using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Authorization;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Persistence;
using QuanLyThieuNhi.Persistence.Identity;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class CheckInOpsWebTests
{
    private const string Api = "api/checkin-ops";
    private static readonly DateOnly Monday = new(2026, 12, 7);

    [LocalDbExcelFact]
    public async Task AttendanceCatalogRoutesUseTheirResourceAndPreserveTransferEffectiveDate()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var people = await SeedPeopleAsync(fixture);
        var client = fixture.Client;
        var year = people.Scope.Year;
        var source = people.Scope.Class;
        var dates = $"yearId={year:D}&classId={source:D}";
        using var anonymous = await client.GetAsync("/api/NamHoc/attendance");
        await RequireStatus(anonymous, HttpStatusCode.Unauthorized);
        var csrf = await LoginAsync(client);

        Assert.Contains(year, await IdsAsync("/api/NamHoc/attendance"));
        var classes = await IdsAsync($"/api/Lop/attendance?yearId={year:D}");
        Assert.Contains(source, classes);
        Assert.Contains(people.NextClass, classes);
        Assert.Contains(people.Teacher, await IdsAsync($"/api/GiaoLyVien/attendance?{dates}&onDate={Monday:yyyy-MM-dd}"));

        using var transfer = await SendAsync(client, HttpMethod.Post, "/api/GhiDanh/transfers", csrf,
            new { yearId = year, studentId = people.Student, sourceClassId = source, targetClassId = people.NextClass, effectiveDate = Monday.AddDays(1) });
        await RequireStatus(transfer, HttpStatusCode.OK);
        Assert.Equal(people.Student, Assert.Single(await IdsAsync($"/api/ThieuNhi/attendance?{dates}&onDate={Monday:yyyy-MM-dd}")));
        Assert.Empty(await IdsAsync($"/api/ThieuNhi/attendance?{dates}&onDate={Monday.AddDays(1):yyyy-MM-dd}"));
        Assert.Equal(people.Student, Assert.Single(await IdsAsync(
            $"/api/ThieuNhi/attendance?yearId={year:D}&classId={people.NextClass:D}&onDate={Monday.AddDays(1):yyyy-MM-dd}")));

        using var invalid = await client.GetAsync($"/api/GiaoLyVien/attendance?classId={source:D}");
        await RequireStatus(invalid, HttpStatusCode.BadRequest);
        using var removed = await client.GetAsync($"/{Api}/catalog");
        await RequireStatus(removed, HttpStatusCode.NotFound);
        using var removedShort = await client.GetAsync("/api/DiemDanh/catalog");
        await RequireStatus(removedShort, HttpStatusCode.NotFound);

        async Task<Guid[]> IdsAsync(string path)
        {
            using var response = await client.GetAsync(path);
            await RequireStatus(response, HttpStatusCode.OK);
            using var json = await CheckInApiFixture.ReadJson(response);
            return json.RootElement.EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToArray();
        }
    }

    [LocalDbExcelFact]
    public async Task AutomaticScheduleTickCreatesAndKeepsSameOccurrence()
    {
        var clock = new WebClock(new DateTimeOffset(2026, 12, 6, 0, 0, 0, TimeSpan.Zero));
        await using var fixture = await CheckInApiFixture.StartAsync(services => services.AddSingleton<TimeProvider>(clock));
        var catalog = await SeedAsync(fixture);
        var csrf = await LoginAsync(fixture.Client);
        await CreateScheduleAsync(fixture.Client, csrf, catalog, "08:00:00", "09:00:00");

        async Task TickAsync() => await fixture.RunInScopeAsync(async services =>
        {
            var type = typeof(QuanLyThieuNhi.Controllers.CheckInOpsController).Assembly
                .GetType("QuanLyThieuNhi.Services.CheckInScheduleTick");
            Assert.NotNull(type);
            var runner = services.GetRequiredService(type);
            var run = type.GetMethod("RunOnceAsync");
            Assert.NotNull(run);
            await Assert.IsAssignableFrom<Task>(run.Invoke(runner, [fixture.AdminId, 2, CancellationToken.None]));
        });

        await TickAsync();
        var first = Assert.Single(await SessionsAsync(fixture.Client, catalog, Monday, Monday));
        await TickAsync();
        var second = Assert.Single(await SessionsAsync(fixture.Client, catalog, Monday, Monday));
        Assert.Equal(first.Id, second.Id);
        Assert.Equal(first.OpensAt, second.OpensAt);
    }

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
    public async Task ExistingIdentityCookieCanReadBothWeeklyScheduleRoutes()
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
        using var relocated = await fixture.Client.GetAsync($"/api/LichDiemDanh/weekly?yearId={scope.Year}&classId={scope.Class}");
        await RequireStatus(relocated, HttpStatusCode.OK);
        using var relocatedDocument = await CheckInApiFixture.ReadJson(relocated);
        Assert.Equal(document.RootElement.GetRawText(), relocatedDocument.RootElement.GetRawText());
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

        using var moved = await SendAsync(client, HttpMethod.Put, $"/api/LichDiemDanh/weekly/{first}/exceptions/{Monday:yyyy-MM-dd}", csrf,
            new { cancelled = false, opensAt = "07:30:00", closesAt = "08:30:00",
                studentAttendanceEnabled = true, catechistAttendanceEnabled = true });
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        using var cancelled = await SendAsync(client, HttpMethod.Put, $"schedules/{second}/exceptions/{Monday:yyyy-MM-dd}", csrf,
            new { cancelled = true });
        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);
        await GenerateAsync(client, csrf, scope, Monday, Monday);
        var updated = await SessionsAsync(client, scope, Monday, Monday);
        using var legacyList = await client.GetAsync($"{Api}/sessions?yearId={scope.Year}&classId={scope.Class}&fromDate={Monday:yyyy-MM-dd}&untilDate={Monday:yyyy-MM-dd}");
        using var shortList = await client.GetAsync($"/api/DiemDanh/sessions?yearId={scope.Year}&classId={scope.Class}&fromDate={Monday:yyyy-MM-dd}&untilDate={Monday:yyyy-MM-dd}");
        await RequireStatus(legacyList, HttpStatusCode.OK);
        await RequireStatus(shortList, HttpStatusCode.OK);
        using var legacyListBody = await CheckInApiFixture.ReadJson(legacyList);
        using var shortListBody = await CheckInApiFixture.ReadJson(shortList);
        Assert.Equal(legacyListBody.RootElement.GetRawText(), shortListBody.RootElement.GetRawText());
        var rescheduled = Assert.Single(updated, session => session.Id == firstSession.Id);
        Assert.Equal(Monday.ToDateTime(new(0, 30), DateTimeKind.Utc), rescheduled.OpensAt);
        Assert.True(Assert.Single(updated, session => session.Id == secondSession.Id).Cancelled);
    }

    [LocalDbExcelFact]
    public async Task ManualScheduleConflictAbortsGenerationAndOpenedOccurrenceCannotMove()
    {
        var opens = Monday.ToDateTime(new(1, 0), DateTimeKind.Utc);
        var clock = new WebClock(opens.AddHours(-2));
        await using var fixture = await CheckInApiFixture.StartAsync(services => services.AddSingleton<TimeProvider>(clock));
        var scope = await SeedAsync(fixture);
        var client = fixture.Client;
        var csrf = await LoginAsync(client);
        var firstSlot = await CreateScheduleAsync(client, csrf, scope, "08:00:00", "09:00:00");
        await CreateScheduleAsync(client, csrf, scope, "09:00:00", "10:00:00");
        var manual = await CreateManualSessionAsync(client, scope, Monday, opens.AddHours(1));
        using var conflict = await SendAsync(client, HttpMethod.Post, "sessions/generate", csrf,
            new { yearId = scope.Year, classId = scope.Class, fromDate = Monday, untilDate = Monday });
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal(manual, Assert.Single(await SessionsAsync(client, scope, Monday, Monday)).Id);

        using var cancel = await client.PostAsync($"api/v1/admin/attendance-sessions/{manual}/cancel", null);
        await RequireStatus(cancel, HttpStatusCode.NoContent);
        await GenerateAsync(client, csrf, scope, Monday, Monday);
        var generated = (await SessionsAsync(client, scope, Monday, Monday)).Where(session => !session.Cancelled).ToArray();
        Assert.Equal(2, generated.Length);
        var first = Assert.Single(generated, session => session.OpensAt == opens);
        clock.Now = opens;
        using var move = await SendAsync(client, HttpMethod.Put, $"schedules/{firstSlot}/exceptions/{Monday:yyyy-MM-dd}", csrf,
            new { cancelled = false, opensAt = "08:30:00", closesAt = "09:00:00" });
        Assert.Equal(HttpStatusCode.Conflict, move.StatusCode);
        await GenerateAsync(client, csrf, scope, Monday, Monday);
        var frozen = Assert.Single(await SessionsAsync(client, scope, Monday, Monday), session => session.Id == first.Id);
        Assert.Equal(opens, frozen.OpensAt);
        Assert.Equal("Open", frozen.Status);
    }

    [LocalDbExcelFact]
    public async Task OperatorCannotNarrowAWeeklySlotThatExtendsBeyondTheirAssignment()
    {
        var clock = new WebClock(Monday.ToDateTime(new(0, 0), DateTimeKind.Utc));
        await using var fixture = await CheckInApiFixture.StartAsync(services => services.AddSingleton<TimeProvider>(clock));
        var people = await SeedPeopleAsync(fixture);
        var client = fixture.Client;
        var adminCsrf = await LoginAsync(client);
        var slotId = await CreateScheduleAsync(client, adminCsrf, people.Scope, "08:00:00", "09:00:00");
        const string email = "limited-schedule@example.test";
        await fixture.RunInScopeAsync(async services =>
        {
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();
            var roles = services.GetRequiredService<RoleManager<Role>>();
            var db = services.GetRequiredService<AppDbContext>();
            var user = new ApplicationUser { UserName = "limited-schedule", Email = email, EmailConfirmed = true,
                GiaoLyVienId = people.Teacher };
            Assert.True((await users.CreateAsync(user, CheckInApiFixture.Password)).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, AppRoles.User)).Succeeded);
            var role = await roles.FindByNameAsync(AppRoles.User);
            Assert.NotNull(role);
            db.Permissions.AddRange(
                new Permission { RoleId = role.Id, FunctionId = "BUOI_DIEM_DANH", ActionId = "MANAGE_VIEW" },
                new Permission { RoleId = role.Id, FunctionId = "BUOI_DIEM_DANH", ActionId = "UPDATE" });
            await db.SaveChangesAsync();
        });
        using var assigned = await SendAsync(client, HttpMethod.Post, "assignments", adminCsrf,
            new { yearId = people.Scope.Year, classId = people.Scope.Class, catechistId = people.Teacher,
                fromDate = Monday, untilDate = Monday.AddDays(7) });
        await RequireStatus(assigned, HttpStatusCode.OK);
        var path = $"{Api}/schedules?yearId={people.Scope.Year}&classId={people.Scope.Class}";
        using var originalList = await client.GetAsync(path);
        await RequireStatus(originalList, HttpStatusCode.OK);
        using var before = await CheckInApiFixture.ReadJson(originalList);
        var original = Assert.Single(before.RootElement.GetProperty("items").EnumerateArray());
        var version = original.GetProperty("version").GetGuid();

        using var logout = await SendAsync(client, HttpMethod.Post, "auth/logout", adminCsrf);
        await RequireStatus(logout, HttpStatusCode.OK);
        var csrf = await LoginAsync(client, email);
        using var narrowed = await SendAsync(client, HttpMethod.Put, $"schedules/{slotId}", csrf,
            new { yearId = people.Scope.Year, classId = people.Scope.Class, dayOfWeek = (int)DayOfWeek.Monday,
                fromDate = Monday, untilDate = Monday.AddDays(7), opensAt = "08:00:00", closesAt = "09:00:00",
                studentAttendanceEnabled = true, catechistAttendanceEnabled = true, version });
        Assert.Equal(HttpStatusCode.Forbidden, narrowed.StatusCode);
        using var currentList = await client.GetAsync(path);
        await RequireStatus(currentList, HttpStatusCode.OK);
        using var after = await CheckInApiFixture.ReadJson(currentList);
        var current = Assert.Single(after.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal(version, current.GetProperty("version").GetGuid());
        Assert.Equal(Monday.AddMonths(1), DateOnly.Parse(current.GetProperty("untilDate").GetString()!));
    }

    [LocalDbExcelFact]
    public async Task TransferRejectsMissingCsrf()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        await LegacyCookieAsync(fixture.Client);
        using var response = await fixture.Client.PostAsJsonAsync($"{Api}/transfers",
            new { yearId = Guid.NewGuid(), studentId = Guid.NewGuid(), sourceClassId = Guid.NewGuid(),
                targetClassId = Guid.NewGuid(), effectiveDate = Monday });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var relocated = await fixture.Client.PostAsJsonAsync("/api/GhiDanh/transfers",
            new { yearId = Guid.NewGuid(), studentId = Guid.NewGuid(), sourceClassId = Guid.NewGuid(),
                targetClassId = Guid.NewGuid(), effectiveDate = Monday });
        Assert.Equal(HttpStatusCode.BadRequest, relocated.StatusCode);
    }

    [LocalDbExcelFact]
    public async Task CorrectionRejectsMissingCsrf()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        await LegacyCookieAsync(fixture.Client);
        using var response = await fixture.Client.PutAsJsonAsync($"{Api}/sessions/{Guid.NewGuid()}/corrections/Student/{Guid.NewGuid()}",
            new { present = false, reason = "Thiếu token" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [LocalDbExcelFact]
    public async Task TransferChangesNewRosterAtEffectiveDateAndPreservesOpenHistory()
    {
        var previousOpens = Monday.ToDateTime(new(1, 0), DateTimeKind.Utc);
        var clock = new WebClock(previousOpens.AddHours(-1));
        await using var fixture = await CheckInApiFixture.StartAsync(services => services.AddSingleton<TimeProvider>(clock));
        var people = await SeedPeopleAsync(fixture);
        var client = fixture.Client;
        var csrf = await LoginAsync(client);

        using var assignment = await SendAsync(client, HttpMethod.Post, "assignments", csrf,
            new { yearId = people.Scope.Year, classId = people.Scope.Class, catechistId = people.Teacher,
                fromDate = Monday, untilDate = Monday.AddDays(1) });
        await RequireStatus(assignment, HttpStatusCode.OK);
        using var overlap = await SendAsync(client, HttpMethod.Post, "assignments", csrf,
            new { yearId = people.Scope.Year, classId = people.Scope.Class, catechistId = people.Teacher,
                fromDate = Monday, untilDate = Monday.AddDays(2) });
        Assert.Equal(HttpStatusCode.Conflict, overlap.StatusCode);

        var past = await CreateManualSessionAsync(client, people.Scope, Monday, previousOpens);
        clock.Now = previousOpens.AddMinutes(1);
        var effective = Monday.AddDays(1);
        using var transferred = await SendAsync(client, HttpMethod.Post, "/api/GhiDanh/transfers", csrf,
            new { yearId = people.Scope.Year, studentId = people.Student, sourceClassId = people.Scope.Class,
                targetClassId = people.NextClass, effectiveDate = effective });
        await RequireStatus(transferred, HttpStatusCode.OK);

        var source = await CreateManualSessionAsync(client, people.Scope, effective, previousOpens.AddDays(1));
        var destination = await CreateManualSessionAsync(client, people.Scope with { Class = people.NextClass },
            effective, previousOpens.AddDays(1));
        using var pastRoster = await RosterAsync(client, past);
        Assert.Equal(people.Student, Assert.Single(pastRoster.RootElement.GetProperty("students").EnumerateArray())
            .GetProperty("personId").GetGuid());
        Assert.Equal(people.Teacher, Assert.Single(pastRoster.RootElement.GetProperty("catechists").EnumerateArray())
            .GetProperty("personId").GetGuid());

        using var newSource = await RosterAsync(client, source);
        Assert.Empty(newSource.RootElement.GetProperty("students").EnumerateArray());
        Assert.Empty(newSource.RootElement.GetProperty("catechists").EnumerateArray());
        using var newDestination = await RosterAsync(client, destination);
        Assert.Equal(people.Student, Assert.Single(newDestination.RootElement.GetProperty("students").EnumerateArray())
            .GetProperty("personId").GetGuid());
    }

    [LocalDbExcelFact]
    public async Task CorrectionRequiresReason_ChangesVersionAndAudits_AndDoesNotChangeScanReceipt()
    {
        var opens = Monday.ToDateTime(new(1, 0), DateTimeKind.Utc);
        var clock = new WebClock(opens.AddHours(-1));
        await using var fixture = await CheckInApiFixture.StartAsync(services => services.AddSingleton<TimeProvider>(clock));
        var people = await SeedPeopleAsync(fixture);
        var client = fixture.Client;
        var csrf = await LoginAsync(client);
        var session = await CreateManualSessionAsync(client, people.Scope, Monday, opens);
        using var androidLogin = await fixture.LoginAsync();
        await RequireStatus(androidLogin, HttpStatusCode.OK);
        using var auth = await CheckInApiFixture.ReadJson(androidLogin);
        var bearer = auth.RootElement.GetProperty("accessToken").GetString()!;
        clock.Now = opens.AddMinutes(10);
        var studentScan = $"api/v1/attendance-sessions/{session}/students/check-ins";
        var input = new { credential = TestStudentQr, clientRequestId = "phase-two-original-scan", method = "QR" };
        using var scanned = await fixture.SendAuthenticatedAsync(HttpMethod.Post, studentScan, bearer, input);
        await RequireStatus(scanned, HttpStatusCode.OK);
        using var original = await CheckInApiFixture.ReadJson(scanned);
        var version = original.RootElement.GetProperty("version").GetGuid();
        Assert.True(original.RootElement.GetProperty("present").GetBoolean());

        var correction = $"sessions/{session}/corrections/Student/{people.Student}";
        using var noReason = await SendAsync(client, HttpMethod.Put, correction, csrf,
            new { present = false, expectedVersion = version, reason = "  " });
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        using var corrected = await SendAsync(client, HttpMethod.Put, correction, csrf,
            new { present = false, expectedVersion = version, reason = "Đánh dấu nhầm" });
        await RequireStatus(corrected, HttpStatusCode.OK);
        using var current = await CheckInApiFixture.ReadJson(corrected);
        Assert.False(current.RootElement.GetProperty("present").GetBoolean());
        var revised = current.RootElement.GetProperty("version").GetGuid();
        Assert.NotEqual(version, revised);
        var recordId = current.RootElement.GetProperty("id").GetGuid();
        Assert.Equal(original.RootElement.GetProperty("attendanceRecordId").GetGuid(), recordId);

        using var replay = await fixture.SendAuthenticatedAsync(HttpMethod.Post, studentScan, bearer, input);
        await RequireStatus(replay, HttpStatusCode.OK);
        using var receipt = await CheckInApiFixture.ReadJson(replay);
        Assert.Equal(original.RootElement.GetRawText(), receipt.RootElement.GetRawText());
        using var after = await fixture.SendAuthenticatedAsync(HttpMethod.Post, studentScan, bearer,
            input with { clientRequestId = "phase-two-new-scan" });
        await RequireStatus(after, HttpStatusCode.OK);
        using var newScan = await CheckInApiFixture.ReadJson(after);
        Assert.Equal("AlreadyCheckedIn", newScan.RootElement.GetProperty("resultCode").GetString());
        Assert.False(newScan.RootElement.GetProperty("present").GetBoolean());
        Assert.Equal(recordId, newScan.RootElement.GetProperty("attendanceRecordId").GetGuid());

        using var stale = await SendAsync(client, HttpMethod.Put, correction, csrf,
            new { present = false, expectedVersion = version, reason = "Dữ liệu cũ" });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var sameVersion = new { present = true, expectedVersion = revised, checkedInAtUtc = opens.AddMinutes(1),
            checkedOutAtUtc = opens.AddMinutes(8), reason = "Khôi phục theo sổ" };
        var parallel = await Task.WhenAll(SendAsync(client, HttpMethod.Put, correction, csrf, sameVersion),
            SendAsync(client, HttpMethod.Put, correction, csrf, sameVersion));
        try
        {
            Assert.Single(parallel, response => response.StatusCode == HttpStatusCode.OK);
            Assert.Single(parallel, response => response.StatusCode == HttpStatusCode.Conflict);
        }
        finally
        {
            foreach (var response in parallel) response.Dispose();
        }

        using var history = await client.GetAsync($"{Api}/sessions/{session}/corrections");
        await RequireStatus(history, HttpStatusCode.OK);
        using var trail = await CheckInApiFixture.ReadJson(history);
        var audit = trail.RootElement.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(2, audit.Length);
        var removal = Assert.Single(audit, item => item.GetProperty("reason").GetString() == "Đánh dấu nhầm");
        Assert.Equal(fixture.AdminId, removal.GetProperty("actorId").GetGuid());
        Assert.Equal(clock.Now, removal.GetProperty("createdAtUtc").GetDateTimeOffset());
        Assert.True(removal.GetProperty("before").GetProperty("present").GetBoolean());
        Assert.False(removal.GetProperty("after").GetProperty("present").GetBoolean());
        var restored = Assert.Single(audit, item => item.GetProperty("reason").GetString() == "Khôi phục theo sổ");
        Assert.Equal(opens.AddMinutes(8), restored.GetProperty("after").GetProperty("checkedOutAtUtc").GetDateTimeOffset());
    }

    [LocalDbExcelFact]
    public async Task ScopedOperatorCannotTransferOutsideAssignedClasses()
    {
        var opens = Monday.ToDateTime(new(1, 0), DateTimeKind.Utc);
        var clock = new WebClock(opens.AddMinutes(5));
        await using var fixture = await CheckInApiFixture.StartAsync(services => services.AddSingleton<TimeProvider>(clock));
        var people = await SeedPeopleAsync(fixture);
        var client = fixture.Client;
        var adminCsrf = await LoginAsync(client);
        using var assigned = await SendAsync(client, HttpMethod.Post, "assignments", adminCsrf,
            new { yearId = people.Scope.Year, classId = people.Scope.Class, catechistId = people.Teacher,
                fromDate = Monday, untilDate = Monday.AddDays(3) });
        await RequireStatus(assigned, HttpStatusCode.OK);

        const string operatorEmail = "phase-two-scope@example.test";
        await fixture.RunInScopeAsync(async services =>
        {
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();
            var roles = services.GetRequiredService<RoleManager<Role>>();
            var db = services.GetRequiredService<AppDbContext>();
            var user = new ApplicationUser { UserName = "phase-two-operator", Email = operatorEmail, EmailConfirmed = true,
                GiaoLyVienId = people.Teacher };
            Assert.True((await users.CreateAsync(user, CheckInApiFixture.Password)).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, AppRoles.User)).Succeeded);
            var role = await roles.FindByNameAsync(AppRoles.User);
            Assert.NotNull(role);
            db.Permissions.AddRange(
                new Permission { RoleId = role.Id, FunctionId = "BUOI_DIEM_DANH", ActionId = "MANAGE_VIEW" },
                new Permission { RoleId = role.Id, FunctionId = "GHI_DANH", ActionId = "TRANSFER" });
            await db.SaveChangesAsync();
        });

        using var logout = await SendAsync(client, HttpMethod.Post, "auth/logout", adminCsrf);
        await RequireStatus(logout, HttpStatusCode.OK);
        var csrf = await LoginAsync(client, operatorEmail);
        using var allowedClasses = await client.GetAsync($"/api/Lop/attendance?yearId={people.Scope.Year:D}");
        await RequireStatus(allowedClasses, HttpStatusCode.OK);
        using var classes = await CheckInApiFixture.ReadJson(allowedClasses);
        Assert.Equal(people.Scope.Class, Assert.Single(classes.RootElement.EnumerateArray()).GetProperty("id").GetGuid());
        var scopedQuery = $"yearId={people.Scope.Year:D}&classId={people.Scope.Class:D}&onDate={Monday:yyyy-MM-dd}";
        using var noDirectory = await client.GetAsync("/api/GiaoLyVien/attendance?" + scopedQuery);
        await RequireStatus(noDirectory, HttpStatusCode.OK);
        using var directory = await CheckInApiFixture.ReadJson(noDirectory);
        Assert.Empty(directory.RootElement.EnumerateArray());
        using var outsidePeriod = await client.GetAsync(
            $"/api/ThieuNhi/attendance?yearId={people.Scope.Year:D}&classId={people.Scope.Class:D}&onDate={Monday.AddDays(3):yyyy-MM-dd}");
        await RequireStatus(outsidePeriod, HttpStatusCode.Forbidden);
        using var outsideClass = await client.GetAsync(
            $"/api/GiaoLyVien/attendance?yearId={people.Scope.Year:D}&classId={people.NextClass:D}&onDate={Monday:yyyy-MM-dd}");
        await RequireStatus(outsideClass, HttpStatusCode.Forbidden);
        using var transfer = await SendAsync(client, HttpMethod.Post, "transfers", csrf,
            new { yearId = people.Scope.Year, studentId = people.Student, sourceClassId = people.Scope.Class,
                targetClassId = people.NextClass, effectiveDate = Monday.AddDays(1) });
        Assert.Equal(HttpStatusCode.Forbidden, transfer.StatusCode);
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            var enrollment = await db.GhiDanhs.AsNoTracking().SingleAsync(row => row.ThieuNhiId == people.Student);
            Assert.Equal(people.Scope.Class, enrollment.LopId);
        });
    }

    [LocalDbExcelFact]
    public async Task FailedCorrectionAuditRollsBackRecordAndVersion_ThenSameVersionCanRetry()
    {
        var opens = Monday.ToDateTime(new(1, 0), DateTimeKind.Utc);
        var clock = new WebClock(opens.AddHours(-1));
        await using var fixture = await CheckInApiFixture.StartAsync(services => services.AddSingleton<TimeProvider>(clock));
        var people = await SeedPeopleAsync(fixture);
        var client = fixture.Client;
        var csrf = await LoginAsync(client);
        var session = await CreateManualSessionAsync(client, people.Scope, Monday, opens);
        clock.Now = opens.AddMinutes(10);
        var route = $"sessions/{session}/corrections/Student/{people.Student}";
        using var first = await SendAsync(client, HttpMethod.Put, route, csrf, new
        {
            present = true,
            checkedInAtUtc = opens.AddMinutes(1),
            reason = "Điểm danh bằng sổ giấy"
        });
        await RequireStatus(first, HttpStatusCode.OK);
        using var created = await CheckInApiFixture.ReadJson(first);
        var recordId = created.RootElement.GetProperty("id").GetGuid();
        var version = created.RootElement.GetProperty("version").GetGuid();
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER ForceOpsAuditFailure ON AttendanceCorrectionAudits AFTER INSERT AS
                BEGIN
                    THROW 51002, 'Forced correction audit failure', 1;
                END
                """);
        });

        var edit = new { present = false, expectedVersion = version, reason = "Cập nhật lại" };
        using var failed = await SendAsync(client, HttpMethod.Put, route, csrf, edit);
        Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        using var roster = await RosterAsync(client, session);
        var record = Assert.Single(roster.RootElement.GetProperty("students").EnumerateArray()).GetProperty("record");
        Assert.Equal(recordId, record.GetProperty("id").GetGuid());
        Assert.Equal(version, record.GetProperty("version").GetGuid());
        Assert.True(record.GetProperty("present").GetBoolean());
        await fixture.RunInScopeAsync(async services =>
            await services.GetRequiredService<AppDbContext>().Database.ExecuteSqlRawAsync("DROP TRIGGER ForceOpsAuditFailure"));

        using var retried = await SendAsync(client, HttpMethod.Put, route, csrf, edit);
        await RequireStatus(retried, HttpStatusCode.OK);
        using var result = await CheckInApiFixture.ReadJson(retried);
        Assert.False(result.RootElement.GetProperty("present").GetBoolean());
        Assert.NotEqual(version, result.RootElement.GetProperty("version").GetGuid());
        using var audit = await client.GetAsync($"{Api}/sessions/{session}/corrections");
        await RequireStatus(audit, HttpStatusCode.OK);
        using var history = await CheckInApiFixture.ReadJson(audit);
        Assert.Equal(2, history.RootElement.GetProperty("items").EnumerateArray().Count());
    }

    [LocalDbExcelFact]
    public async Task RegenerationRefreshesFutureRosterAfterTransferWithoutChangingOpenedRoster()
    {
        var opens = Monday.ToDateTime(new(1, 0), DateTimeKind.Utc);
        var clock = new WebClock(opens.AddHours(-1));
        await using var fixture = await CheckInApiFixture.StartAsync(services => services.AddSingleton<TimeProvider>(clock));
        var people = await SeedPeopleAsync(fixture);
        var client = fixture.Client;
        var csrf = await LoginAsync(client);
        var effective = Monday.AddDays(1);
        var destination = people.Scope with { Class = people.NextClass };
        await CreateScheduleAsync(client, csrf, people.Scope, "08:00:00", "09:00:00");
        foreach (var target in new[] { people.Scope, destination })
        {
            using var slot = await SendAsync(client, HttpMethod.Post, "schedules", csrf,
                new { yearId = target.Year, classId = target.Class, dayOfWeek = (int)effective.DayOfWeek,
                    fromDate = effective, untilDate = effective.AddDays(15), opensAt = "08:00:00", closesAt = "09:00:00",
                    studentAttendanceEnabled = true, catechistAttendanceEnabled = true });
            await RequireStatus(slot, HttpStatusCode.OK);
            await GenerateAsync(client, csrf, target, effective, effective);
        }
        await GenerateAsync(client, csrf, people.Scope, Monday, Monday);
        var old = Assert.Single(await SessionsAsync(client, people.Scope, Monday, Monday));
        var futureSource = Assert.Single(await SessionsAsync(client, people.Scope, effective, effective));
        var futureTarget = Assert.Single(await SessionsAsync(client, destination, effective, effective));

        using var beforeSource = await RosterAsync(client, futureSource.Id);
        Assert.Equal(people.Student, Assert.Single(beforeSource.RootElement.GetProperty("students").EnumerateArray())
            .GetProperty("personId").GetGuid());
        using var beforeTarget = await RosterAsync(client, futureTarget.Id);
        Assert.Empty(beforeTarget.RootElement.GetProperty("students").EnumerateArray());
        clock.Now = opens.AddMinutes(2);
        using var transferred = await SendAsync(client, HttpMethod.Post, "transfers", csrf,
            new { yearId = people.Scope.Year, studentId = people.Student,
                sourceClassId = people.Scope.Class, targetClassId = people.NextClass, effectiveDate = effective });
        await RequireStatus(transferred, HttpStatusCode.OK);

        await GenerateAsync(client, csrf, people.Scope, Monday, effective);
        await GenerateAsync(client, csrf, destination, effective, effective);
        using var oldRoster = await RosterAsync(client, old.Id);
        Assert.Equal(people.Student, Assert.Single(oldRoster.RootElement.GetProperty("students").EnumerateArray())
            .GetProperty("personId").GetGuid());
        using var sourceRoster = await RosterAsync(client, futureSource.Id);
        Assert.Empty(sourceRoster.RootElement.GetProperty("students").EnumerateArray());
        using var targetRoster = await RosterAsync(client, futureTarget.Id);
        Assert.Equal(people.Student, Assert.Single(targetRoster.RootElement.GetProperty("students").EnumerateArray())
            .GetProperty("personId").GetGuid());
    }

    [LocalDbExcelFact]
    public async Task OperatorCannotShortenAnAssignmentThatExtendsBeyondTheirOwn()
    {
        var clock = new WebClock(Monday.ToDateTime(new(0, 0), DateTimeKind.Utc));
        await using var fixture = await CheckInApiFixture.StartAsync(services => services.AddSingleton<TimeProvider>(clock));
        var people = await SeedPeopleAsync(fixture);
        var client = fixture.Client;
        var adminCsrf = await LoginAsync(client);
        const string email = "limited-assignment@example.test";
        var assignedCatechist = new GiaoLyVien { TenThanh = "Giuse", HoTenDem = "Nguyễn", Ten = "Nhân", NgaySinh = new(1985, 8, 15) };
        await fixture.RunInScopeAsync(async services =>
        {
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();
            var roles = services.GetRequiredService<RoleManager<Role>>();
            var db = services.GetRequiredService<AppDbContext>();
            db.GiaoLyViens.Add(assignedCatechist);
            var user = new ApplicationUser { UserName = "limited-assignment", Email = email, EmailConfirmed = true,
                GiaoLyVienId = people.Teacher };
            Assert.True((await users.CreateAsync(user, CheckInApiFixture.Password)).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, AppRoles.User)).Succeeded);
            var role = await roles.FindByNameAsync(AppRoles.User);
            Assert.NotNull(role);
            db.Permissions.AddRange(
                new Permission { RoleId = role.Id, FunctionId = "BUOI_DIEM_DANH", ActionId = "MANAGE_VIEW" },
                new Permission { RoleId = role.Id, FunctionId = "PHAN_CONG_GIAO_LY_VIEN", ActionId = "UPDATE" });
            await db.SaveChangesAsync();
        });

        var original = new { yearId = people.Scope.Year, classId = people.Scope.Class, catechistId = assignedCatechist.Id,
            fromDate = Monday, untilDate = Monday.AddMonths(1) };
        using var assigned = await SendAsync(client, HttpMethod.Post, "assignments", adminCsrf, original);
        await RequireStatus(assigned, HttpStatusCode.OK);
        using var response = await CheckInApiFixture.ReadJson(assigned);
        var id = response.RootElement.GetProperty("id").GetGuid();
        using var scoped = await SendAsync(client, HttpMethod.Post, "assignments", adminCsrf,
            original with { catechistId = people.Teacher, untilDate = Monday.AddDays(7) });
        await RequireStatus(scoped, HttpStatusCode.OK);
        var updatedUntil = original.untilDate.AddDays(1);
        using var missingCsrf = await client.PutAsJsonAsync($"{Api}/assignments/{id}", original with { untilDate = updatedUntil });
        await RequireStatus(missingCsrf, HttpStatusCode.BadRequest);
        using var updated = await SendAsync(client, HttpMethod.Put, $"assignments/{id}", adminCsrf,
            original with { untilDate = updatedUntil });
        await RequireStatus(updated, HttpStatusCode.OK);
        using var listed = await client.GetAsync($"{Api}/assignments?yearId={people.Scope.Year}&classId={people.Scope.Class}");
        await RequireStatus(listed, HttpStatusCode.OK);
        using var list = await CheckInApiFixture.ReadJson(listed);
        var saved = Assert.Single(list.RootElement.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetGuid() == id);
        Assert.Equal(updatedUntil, saved.GetProperty("untilDate").Deserialize<DateOnly>());
        using var logout = await SendAsync(client, HttpMethod.Post, "auth/logout", adminCsrf);
        await RequireStatus(logout, HttpStatusCode.OK);

        var csrf = await LoginAsync(client, email);
        using var forbidden = await SendAsync(client, HttpMethod.Put, $"assignments/{id}", csrf,
            original with { untilDate = Monday.AddDays(7) });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            var row = await db.CatechistAssignments.AsNoTracking().SingleAsync(assignment => assignment.Id == id);
            Assert.Equal(updatedUntil, row.UntilDate);
        });
    }

    private const string TestStudentQr = "dddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddd";

    private static async Task<PeopleCatalog> SeedPeopleAsync(CheckInApiFixture fixture)
    {
        var scope = await SeedAsync(fixture);
        var other = new Lop { NamHocId = scope.Year, TenLop = "Lớp nhận", PhanNganh = PhanNganh.AuNhi };
        var person = new ThieuNhi { TenThanh = "Maria", HoTenDem = "Nguyễn", Ten = "An", NgaySinh = new(2016, 8, 4) };
        var teacher = new GiaoLyVien { TenThanh = "Giuse", HoTenDem = "Trần", Ten = "Bảo", NgaySinh = new(1996, 12, 1) };
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            var originalClass = await db.Lops.SingleAsync(lop => lop.Id == scope.Class);
            db.AddRange(other, person, teacher, GhiDanh.Create(person.Id, originalClass, DateTime.UtcNow),
                new PersonQrCode { Code = TestStudentQr, ThieuNhiId = person.Id });
            await db.SaveChangesAsync();
        });
        return new(scope, other.Id, person.Id, teacher.Id);
    }

    private static async Task<Guid> CreateManualSessionAsync(HttpClient client, Catalog scope, DateOnly date, DateTimeOffset opens)
    {
        using var response = await client.PostAsJsonAsync("api/v1/admin/attendance-sessions",
            new { yearId = scope.Year, classId = scope.Class, date, opensAtUtc = opens, closesAtUtc = opens.AddHours(1),
                studentAttendanceEnabled = true, catechistAttendanceEnabled = true });
        await RequireStatus(response, HttpStatusCode.Created);
        using var body = await CheckInApiFixture.ReadJson(response);
        return body.RootElement.GetProperty("id").GetGuid();
    }

    private static async Task<JsonDocument> RosterAsync(HttpClient client, Guid id)
    {
        using var response = await client.GetAsync($"{Api}/sessions/{id}/roster");
        await RequireStatus(response, HttpStatusCode.OK);
        return await CheckInApiFixture.ReadJson(response);
    }

    private static async Task LegacyCookieAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("api/Auth/login",
            new { userName = CheckInApiFixture.UserName, password = CheckInApiFixture.Password });
        await RequireStatus(response, HttpStatusCode.OK);
    }

    private sealed record PeopleCatalog(Catalog Scope, Guid NextClass, Guid Student, Guid Teacher);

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

    private static async Task<string> LoginAsync(HttpClient client, string email = CheckInApiFixture.Email)
    {
        var initial = await CsrfAsync(client);
        using var response = await SendAsync(client, HttpMethod.Post, "auth/login", initial,
            new { email, password = CheckInApiFixture.Password });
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
