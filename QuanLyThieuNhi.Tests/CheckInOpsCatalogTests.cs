using System.Net;
using System.Net.Http.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Persistence;
using QuanLyThieuNhi.Domain.Enums;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class CheckInOpsCatalogTests
{
    private const string Root = "/api/checkin-ops";
    private const string Catalog = Root + "/catalog-admin";

    [LocalDbExcelFact]
    public async Task CatalogCookieAndCsrfProtectCrud_AndExcelUsesVersionedWorkbook()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var client = fixture.Client;
        using var unauthorized = await client.GetAsync(Catalog + "/years");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        using var login = await client.PostAsJsonAsync("/api/Auth/login",
            new { userName = CheckInApiFixture.UserName, password = CheckInApiFixture.Password });
        await RequireStatus(login, HttpStatusCode.OK);
        using var csrfResponse = await client.GetAsync(Root + "/auth/csrf");
        await RequireStatus(csrfResponse, HttpStatusCode.OK);
        using var csrfBody = await CheckInApiFixture.ReadJson(csrfResponse);
        var csrf = csrfBody.RootElement.GetProperty("requestToken").GetString()!;

        var year = new { tenNamHoc = "2027–2028", tuNgay = new DateOnly(2027, 9, 1), denNgay = new DateOnly(2028, 7, 1) };
        using var missingCsrf = await client.PostAsJsonAsync(Catalog + "/years", year);
        Assert.Equal(HttpStatusCode.BadRequest, missingCsrf.StatusCode);
        using var createdYear = await SendAsync(client, HttpMethod.Post, Catalog + "/years", csrf, JsonContent.Create(year));
        await RequireStatus(createdYear, HttpStatusCode.Created);
        using var yearResult = await CheckInApiFixture.ReadJson(createdYear);
        var yearId = yearResult.RootElement.GetProperty("id").GetGuid();
        using var yearDetails = await client.GetAsync(createdYear.Headers.Location);
        await RequireStatus(yearDetails, HttpStatusCode.OK);

        var query = $"templateId=003&yearId={yearId:D}";
        using var template = await client.GetAsync(Catalog + "/classes/import/template?" + query);
        await RequireStatus(template, HttpStatusCode.OK);
        using var workbook = new XLWorkbook(new MemoryStream(await template.Content.ReadAsByteArrayAsync()));
        workbook.Worksheet(1).Cell(5, 1).Value = "Ấu Nhi";
        workbook.Worksheet(1).Cell(5, 2).Value = "Lớp nhập";
        var bytes = ExcelWorkbookEdits.Save(workbook, await template.Content.ReadAsByteArrayAsync());

        using var preview = await SendAsync(client, HttpMethod.Post, Catalog + "/classes/import/validate?" + query, csrf, File(bytes));
        await RequireStatus(preview, HttpStatusCode.OK);
        using var previewResult = await CheckInApiFixture.ReadJson(preview);
        Assert.Equal(1, previewResult.RootElement.GetProperty("data").GetProperty("created").GetInt32());

        using var imported = await SendAsync(client, HttpMethod.Post, Catalog + "/classes/import?" + query,
            csrf, File(bytes), "catalog-excel-fixture");
        await RequireStatus(imported, HttpStatusCode.OK);
        using var classes = await client.GetAsync(Catalog + $"/classes?yearId={yearId:D}");
        await RequireStatus(classes, HttpStatusCode.OK);
        using var classJson = await CheckInApiFixture.ReadJson(classes);
        var id = Assert.Single(classJson.RootElement.EnumerateArray()).GetProperty("id").GetGuid();

        using var update = await SendAsync(client, HttpMethod.Put, Catalog + $"/classes/{id:D}", csrf,
            JsonContent.Create(new { tenLop = "Lớp đã sửa", phanNganh = PhanNganh.AuNhi, namHocId = yearId }));
        await RequireStatus(update, HttpStatusCode.NoContent);
        using var exported = await client.GetAsync(Catalog + "/classes/export?" + query);
        await RequireStatus(exported, HttpStatusCode.OK);
        using var export = new XLWorkbook(new MemoryStream(await exported.Content.ReadAsByteArrayAsync()));
        Assert.Equal("Lớp đã sửa", export.Worksheet(1).Cell(5, 2).GetString());

        using var delete = await SendAsync(client, HttpMethod.Delete, Catalog + $"/classes/{id:D}", csrf);
        await RequireStatus(delete, HttpStatusCode.NoContent);
        using var missing = await client.GetAsync(Catalog + $"/classes/{id:D}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [LocalDbExcelFact]
    public async Task BulkDeleteChecksSnapshotDependenciesAndKeepsAllSelectedRowsOnConflict()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var year = new NamHoc { TenNamHoc = "Năm thử xóa", TuNgay = new(2027, 1, 1), DenNgay = new(2027, 12, 31) };
        var locked = new Lop { NamHocId = year.Id, TenLop = "Lớp có lịch sử", PhanNganh = PhanNganh.AuNhi };
        var first = new Lop { NamHocId = year.Id, TenLop = "Lớp trống A", PhanNganh = PhanNganh.AuNhi };
        var second = new Lop { NamHocId = year.Id, TenLop = "Lớp trống B", PhanNganh = PhanNganh.AuNhi };
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            var start = new DateTimeOffset(2027, 1, 2, 1, 0, 0, TimeSpan.Zero);
            db.AddRange(year, locked, first, second, new AttendanceSession
            {
                YearId = year.Id, ClassId = locked.Id, ClassName = locked.TenLop, Date = new(2027, 1, 2),
                OpensAtUtc = start, ClosesAtUtc = start.AddHours(1), StudentAttendanceEnabled = true
            });
            await db.SaveChangesAsync();
        });

        using var login = await fixture.Client.PostAsJsonAsync("/api/Auth/login",
            new { userName = CheckInApiFixture.UserName, password = CheckInApiFixture.Password });
        await RequireStatus(login, HttpStatusCode.OK);
        using var csrfResponse = await fixture.Client.GetAsync(Root + "/auth/csrf");
        using var csrfBody = await CheckInApiFixture.ReadJson(csrfResponse);
        var csrf = csrfBody.RootElement.GetProperty("requestToken").GetString()!;
        var mixed = new { ids = new[] { first.Id, locked.Id } };
        using var preview = await SendAsync(fixture.Client, HttpMethod.Post, Catalog + "/classes/bulk/preview",
            csrf, JsonContent.Create(mixed));
        await RequireStatus(preview, HttpStatusCode.OK);
        using var previewJson = await CheckInApiFixture.ReadJson(preview);
        Assert.False(previewJson.RootElement.GetProperty("canDelete").GetBoolean());
        var blocked = Assert.Single(previewJson.RootElement.GetProperty("items").EnumerateArray(),
            row => row.GetProperty("reason").ValueKind != System.Text.Json.JsonValueKind.Null);
        Assert.Equal(locked.Id, blocked.GetProperty("id").GetGuid());

        using var rejected = await SendAsync(fixture.Client, HttpMethod.Post, Catalog + "/classes/bulk/delete",
            csrf, JsonContent.Create(mixed));
        await RequireStatus(rejected, HttpStatusCode.Conflict);
        using var firstBefore = await fixture.Client.GetAsync(Catalog + $"/classes/{first.Id:D}");
        await RequireStatus(firstBefore, HttpStatusCode.OK);

        using var removed = await SendAsync(fixture.Client, HttpMethod.Post, Catalog + "/classes/bulk/delete",
            csrf, JsonContent.Create(new { ids = new[] { first.Id, second.Id } }));
        await RequireStatus(removed, HttpStatusCode.NoContent);
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            Assert.Equal(locked.Id, await db.Lops.Where(x => x.NamHocId == year.Id).Select(x => x.Id).SingleAsync());
            Assert.True(await db.AttendanceSessions.AnyAsync(x => x.ClassId == locked.Id));
        });
    }

    private static MultipartFormDataContent File(byte[] content)
    {
        var body = new MultipartFormDataContent();
        body.Add(new ByteArrayContent(content), "file", "fixture.xlsx");
        return body;
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, string csrf,
        HttpContent? content = null, string? key = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        if (key is not null)
            request.Headers.Add("Idempotency-Key", key);
        return await client.SendAsync(request);
    }

    private static async Task RequireStatus(HttpResponseMessage response, HttpStatusCode status)
    {
        if (response.StatusCode != status)
            Assert.Fail($"{response.RequestMessage?.RequestUri}: HTTP {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }
}
