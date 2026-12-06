using System.Net;
using System.Net.Http.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Domain.Entities.Authorization;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Persistence;
using QuanLyThieuNhi.Persistence.Identity;
using QuanLyThieuNhi.Domain.Enums;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class CheckInOpsCatalogTests
{
    private const string Root = "/api/checkin-ops";
    private const string Catalog = Root + "/catalog-admin";

    [LocalDbExcelFact]
    public async Task CatalogDeletionPreservesTheWireContractForMissingRecords()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var client = fixture.Client;
        var csrf = await LoginAndGetCsrfAsync(client);
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var resources = new[]
        {
            (Controller: "/api/NamHoc", Bulk: "/api/NamHoc/bulk", Missing: HttpStatusCode.NotFound),
            (Controller: "/api/Lop", Bulk: "/api/Lop/catalog/bulk", Missing: HttpStatusCode.NotFound),
            (Controller: "/api/ThieuNhi", Bulk: "/api/ThieuNhi/bulk", Missing: HttpStatusCode.Conflict),
            (Controller: "/api/GiaoLyVien", Bulk: "/api/GiaoLyVien/bulk", Missing: HttpStatusCode.Conflict)
        };

        foreach (var (controller, bulk, missingStatus) in resources)
        {
            using var preview = await SendAsync(client, HttpMethod.Post, bulk + "/preview", csrf, JsonContent.Create(new { ids }));
            await RequireStatus(preview, HttpStatusCode.OK);
            using var payload = await CheckInApiFixture.ReadJson(preview);
            Assert.False(payload.RootElement.GetProperty("canDelete").GetBoolean());
            var items = payload.RootElement.GetProperty("items").EnumerateArray().ToArray();
            Assert.Equal(ids, items.Select(item => item.GetProperty("id").GetGuid()));
            Assert.All(items, item =>
            {
                Assert.Equal("Bản ghi không còn tồn tại.", item.GetProperty("reason").GetString());
                Assert.False(item.TryGetProperty("exists", out _));
            });

            using var noIds = await SendAsync(client, HttpMethod.Post, bulk + "/preview", csrf, JsonContent.Create(new { }));
            await RequireStatus(noIds, HttpStatusCode.BadRequest);
            using var validationError = await CheckInApiFixture.ReadJson(noIds);
            Assert.Equal("VALIDATION_ERROR", validationError.RootElement.GetProperty("code").GetString());

            using var blocked = await SendAsync(client, HttpMethod.Post, bulk + "/delete", csrf, JsonContent.Create(new { ids }));
            await RequireStatus(blocked, HttpStatusCode.Conflict);
            using var blockedError = await CheckInApiFixture.ReadJson(blocked);
            Assert.Equal("CATALOG_DELETE_BLOCKED", blockedError.RootElement.GetProperty("code").GetString());

            using var missing = await SendAsync(client, HttpMethod.Delete, $"{controller}/{ids[0]:D}", csrf);
            await RequireStatus(missing, missingStatus);
        }
    }

    [LocalDbExcelFact]
    public async Task SchoolYearCrudUsesOnlyControllerRoutesAndRequiresCsrf()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var client = fixture.Client;
        const string route = "/api/NamHoc";
        var body = new { tenNamHoc = "Năm CRUD chuẩn", tuNgay = new DateOnly(2030, 1, 1), denNgay = new DateOnly(2030, 12, 31) };
        var csrf = await LoginAndGetCsrfAsync(client);
        using var noCreateToken = await client.PostAsJsonAsync(route, body);
        await RequireCsrfFailureAsync(noCreateToken);
        using var created = await SendAsync(client, HttpMethod.Post, route, csrf, JsonContent.Create(body));
        await RequireStatus(created, HttpStatusCode.Created);
        using var createdJson = await CheckInApiFixture.ReadJson(created);
        var id = createdJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        var detailsPath = $"{route}/{id:D}";
        Assert.Equal(detailsPath, created.Headers.Location?.AbsolutePath);
        using var details = await client.GetAsync(created.Headers.Location);
        await RequireStatus(details, HttpStatusCode.OK);
        using var detailsJson = await CheckInApiFixture.ReadJson(details);
        Assert.Equal(body.tenNamHoc, detailsJson.RootElement.GetProperty("data").GetProperty("tenNamHoc").GetString());

        var updated = body with { tenNamHoc = "Năm sau cập nhật" };
        using var noUpdateToken = await client.PutAsJsonAsync(detailsPath, updated);
        await RequireCsrfFailureAsync(noUpdateToken);
        using var saved = await SendAsync(client, HttpMethod.Put, detailsPath, csrf, JsonContent.Create(updated));
        await RequireStatus(saved, HttpStatusCode.NoContent);
        using var list = await client.GetAsync(route);
        await RequireStatus(list, HttpStatusCode.OK);
        using var listJson = await CheckInApiFixture.ReadJson(list);
        var row = Assert.Single(listJson.RootElement.GetProperty("data").EnumerateArray(),
            item => item.GetProperty("id").GetGuid() == id);
        Assert.Equal(updated.tenNamHoc, row.GetProperty("tenNamHoc").GetString());

        foreach (var alias in new[] { Catalog + "/years", route + "/catalog" })
        {
            using var oldList = await client.GetAsync(alias);
            await RequireStatus(oldList, HttpStatusCode.NotFound);
            using var oldDetails = await client.GetAsync($"{alias}/{id:D}");
            await RequireStatus(oldDetails, HttpStatusCode.NotFound);
            using var oldCreate = await SendAsync(client, HttpMethod.Post, alias, csrf, JsonContent.Create(body));
            await RequireStatus(oldCreate, alias == route + "/catalog" ? HttpStatusCode.MethodNotAllowed : HttpStatusCode.NotFound);
            using var oldUpdate = await SendAsync(client, HttpMethod.Put, $"{alias}/{id:D}", csrf, JsonContent.Create(updated));
            await RequireStatus(oldUpdate, HttpStatusCode.NotFound);
            using var oldDelete = await SendAsync(client, HttpMethod.Delete, $"{alias}/{id:D}", csrf);
            await RequireStatus(oldDelete, HttpStatusCode.NotFound);
        }

        using var noDeleteToken = await client.DeleteAsync(detailsPath);
        await RequireCsrfFailureAsync(noDeleteToken);
        using var removed = await SendAsync(client, HttpMethod.Delete, detailsPath, csrf);
        await RequireStatus(removed, HttpStatusCode.NoContent);
        using var missing = await SendAsync(client, HttpMethod.Delete, detailsPath, csrf);
        await RequireStatus(missing, HttpStatusCode.NotFound);
        using var empty = await SendAsync(client, HttpMethod.Delete, $"{route}/{Guid.Empty:D}", csrf);
        await RequireStatus(empty, HttpStatusCode.BadRequest);
    }

    [LocalDbExcelFact]
    public async Task SchoolYearSingleDeleteAndBulkKeepDependencies()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var withClass = new NamHoc { TenNamHoc = "Năm còn lớp", TuNgay = new(2026, 1, 1), DenNgay = new(2026, 12, 31) };
        var clean = new NamHoc { TenNamHoc = "Năm trống", TuNgay = new(2027, 1, 1), DenNgay = new(2027, 12, 31) };
        var lop = new Lop { NamHocId = withClass.Id, TenLop = "Lớp cần giữ", PhanNganh = PhanNganh.AuNhi };
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            db.AddRange(withClass, clean, lop);
            await db.SaveChangesAsync();
        });
        var client = fixture.Client;
        var csrf = await LoginAndGetCsrfAsync(client);
        using var attendanceYears = await client.GetAsync("/api/NamHoc/attendance");
        await RequireStatus(attendanceYears, HttpStatusCode.OK);
        using var conflict = await SendAsync(client, HttpMethod.Delete, $"/api/NamHoc/{withClass.Id:D}", csrf);
        await RequireStatus(conflict, HttpStatusCode.Conflict);
        using var error = await CheckInApiFixture.ReadJson(conflict);
        Assert.Equal("CATALOG_DELETE_BLOCKED", error.RootElement.GetProperty("code").GetString());

        var selection = new { ids = new[] { clean.Id, withClass.Id } };
        const string bulk = "/api/NamHoc/bulk";
        foreach (var operation in new[] { "preview", "delete" })
        {
            using var missingCsrf = await client.PostAsJsonAsync($"{bulk}/{operation}", selection);
            await RequireCsrfFailureAsync(missingCsrf);
            foreach (var oldBulk in new[] { Catalog + "/years/bulk", "/api/NamHoc/catalog/bulk" })
            {
                using var oldRoute = await SendAsync(client, HttpMethod.Post, $"{oldBulk}/{operation}", csrf, JsonContent.Create(selection));
                await RequireStatus(oldRoute, HttpStatusCode.NotFound);
            }
        }

        using var preview = await SendAsync(client, HttpMethod.Post, bulk + "/preview", csrf, JsonContent.Create(selection));
        await RequireStatus(preview, HttpStatusCode.OK);
        Assert.True(preview.Headers.CacheControl?.NoStore);
        using var previewJson = await CheckInApiFixture.ReadJson(preview);
        Assert.False(previewJson.RootElement.GetProperty("canDelete").GetBoolean());
        using var bulkConflict = await SendAsync(client, HttpMethod.Post, bulk + "/delete", csrf, JsonContent.Create(selection));
        await RequireStatus(bulkConflict, HttpStatusCode.Conflict);
        using var bulkError = await CheckInApiFixture.ReadJson(bulkConflict);
        Assert.Equal("CATALOG_DELETE_BLOCKED", bulkError.RootElement.GetProperty("code").GetString());
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            Assert.Equal(2, await db.NamHocs.CountAsync(row => row.Id == withClass.Id || row.Id == clean.Id));
            Assert.True(await db.Lops.AnyAsync(row => row.Id == lop.Id));
        });

        using var removed = await SendAsync(client, HttpMethod.Post, bulk + "/delete", csrf, JsonContent.Create(new { ids = new[] { clean.Id } }));
        await RequireStatus(removed, HttpStatusCode.NoContent);
        using var missing = await client.GetAsync($"/api/NamHoc/{clean.Id:D}");
        await RequireStatus(missing, HttpStatusCode.NotFound);
    }

    [LocalDbExcelFact]
    public Task CatechistCrudUsesOnlyControllerRoutesAndRequiresCsrf() =>
        VerifyProfileRoutesAsync("GiaoLyVien", "catechists", "001");

    [LocalDbExcelFact]
    public Task StudentCrudUsesOnlyControllerRoutesAndRequiresCsrf() =>
        VerifyProfileRoutesAsync("ThieuNhi", "students", "002");

    [LocalDbExcelFact]
    public async Task ClassCrudUsesOnlyControllerRoutesAndRequiresCsrf()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var client = fixture.Client;
        var year = new NamHoc { TenNamHoc = "Năm CRUD lớp", TuNgay = new(2030, 1, 1), DenNgay = new(2030, 12, 31) };
        var otherYear = new NamHoc { TenNamHoc = "Năm khác", TuNgay = new(2031, 1, 1), DenNgay = new(2031, 12, 31) };
        var otherClass = new Lop { NamHocId = otherYear.Id, TenLop = "Lớp năm khác", PhanNganh = PhanNganh.AuNhi };
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            db.AddRange(year, otherYear, otherClass);
            await db.SaveChangesAsync();
        });

        var csrf = await LoginAndGetCsrfAsync(client);
        const string route = "/api/Lop";
        var body = new { namHocId = year.Id, tenLop = "Lớp chuẩn", phanNganh = PhanNganh.AuNhi };
        using var noCreateToken = await client.PostAsJsonAsync(route, body);
        await RequireCsrfFailureAsync(noCreateToken);
        using var created = await SendAsync(client, HttpMethod.Post, route, csrf, JsonContent.Create(body));
        await RequireStatus(created, HttpStatusCode.Created);
        using var createdJson = await CheckInApiFixture.ReadJson(created);
        var id = createdJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        Assert.Equal($"{route}/{id:D}", created.Headers.Location?.AbsolutePath);
        using var details = await client.GetAsync(created.Headers.Location);
        await RequireStatus(details, HttpStatusCode.OK);

        var updated = body with { tenLop = "Lớp sau cập nhật" };
        using var noUpdateToken = await client.PutAsJsonAsync($"{route}/{id:D}", updated);
        await RequireCsrfFailureAsync(noUpdateToken);
        using var saved = await SendAsync(client, HttpMethod.Put, $"{route}/{id:D}", csrf, JsonContent.Create(updated));
        await RequireStatus(saved, HttpStatusCode.NoContent);
        using var filtered = await client.GetAsync($"{route}?namHocId={year.Id:D}");
        await RequireStatus(filtered, HttpStatusCode.OK);
        using var filteredJson = await CheckInApiFixture.ReadJson(filtered);
        var row = Assert.Single(filteredJson.RootElement.GetProperty("data").EnumerateArray());
        Assert.Equal(id, row.GetProperty("id").GetGuid());
        Assert.Equal(updated.tenLop, row.GetProperty("tenLop").GetString());
        using var all = await client.GetAsync(route);
        using var allJson = await CheckInApiFixture.ReadJson(all);
        Assert.Contains(allJson.RootElement.GetProperty("data").EnumerateArray(),
            item => item.GetProperty("id").GetGuid() == otherClass.Id);

        foreach (var alias in new[] { Catalog + "/classes", route + "/catalog" })
        {
            using var oldList = await client.GetAsync(alias);
            await RequireStatus(oldList, HttpStatusCode.NotFound);
            using var oldDetails = await client.GetAsync($"{alias}/{id:D}");
            await RequireStatus(oldDetails, HttpStatusCode.NotFound);
            using var oldCreate = await SendAsync(client, HttpMethod.Post, alias, csrf, JsonContent.Create(body));
            await RequireStatus(oldCreate, HttpStatusCode.NotFound);
            using var oldUpdate = await SendAsync(client, HttpMethod.Put, $"{alias}/{id:D}", csrf, JsonContent.Create(updated));
            await RequireStatus(oldUpdate, HttpStatusCode.NotFound);
            using var oldDelete = await SendAsync(client, HttpMethod.Delete, $"{alias}/{id:D}", csrf);
            await RequireStatus(oldDelete, HttpStatusCode.NotFound);
        }

        using var noDeleteToken = await client.DeleteAsync($"{route}/{id:D}");
        await RequireCsrfFailureAsync(noDeleteToken);
        using var removed = await SendAsync(client, HttpMethod.Delete, $"{route}/{id:D}", csrf);
        await RequireStatus(removed, HttpStatusCode.NoContent);
        using var missing = await SendAsync(client, HttpMethod.Delete, $"{route}/{id:D}", csrf);
        await RequireStatus(missing, HttpStatusCode.NotFound);
        using var empty = await SendAsync(client, HttpMethod.Delete, $"{route}/{Guid.Empty:D}", csrf);
        await RequireStatus(empty, HttpStatusCode.BadRequest);
    }

    [LocalDbExcelFact]
    public async Task ClassAndSchoolYearCrudHonorGrantsWithoutAttendanceManageView()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var client = fixture.Client;
        const string userName = "lop-reader";
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();
            var roles = services.GetRequiredService<RoleManager<Role>>();
            var user = new ApplicationUser { UserName = userName, Email = "lop-reader@example.test", EmailConfirmed = true };
            Assert.True((await users.CreateAsync(user, CheckInApiFixture.Password)).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, AppRoles.User)).Succeeded);
            var role = await roles.FindByNameAsync(AppRoles.User);
            Assert.NotNull(role);
            db.Permissions.Add(new Permission { RoleId = role.Id, FunctionId = FunctionIds.Lop, ActionId = ActionIds.View });
            db.Permissions.Add(new Permission { RoleId = role.Id, FunctionId = FunctionIds.NamHoc, ActionId = ActionIds.View });
            db.Permissions.Add(new Permission { RoleId = role.Id, FunctionId = FunctionIds.NamHoc, ActionId = ActionIds.Delete });
            await db.SaveChangesAsync();
        });
        var csrf = await LoginAndGetCsrfAsync(client, userName);
        using var allowed = await client.GetAsync("/api/Lop");
        await RequireStatus(allowed, HttpStatusCode.OK);
        using var denied = await SendAsync(client, HttpMethod.Post, "/api/Lop", csrf,
            JsonContent.Create(new { namHocId = Guid.NewGuid(), tenLop = "Lớp", phanNganh = PhanNganh.AuNhi }));
        await RequireStatus(denied, HttpStatusCode.Forbidden);
        using var allowedYears = await client.GetAsync("/api/NamHoc");
        await RequireStatus(allowedYears, HttpStatusCode.OK);
        using var deniedYearWrite = await SendAsync(client, HttpMethod.Post, "/api/NamHoc", csrf,
            JsonContent.Create(new { tenNamHoc = "Năm bị từ chối", tuNgay = "2027-01-01", denNgay = "2027-12-31" }));
        await RequireStatus(deniedYearWrite, HttpStatusCode.Forbidden);
        await RequireBulkForbiddenAsync();

        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            var roles = services.GetRequiredService<RoleManager<Role>>();
            var role = await roles.FindByNameAsync(AppRoles.User);
            Assert.NotNull(role);
            var deleteGrant = await db.Permissions.SingleAsync(p => p.RoleId == role.Id &&
                p.FunctionId == FunctionIds.NamHoc && p.ActionId == ActionIds.Delete);
            db.Permissions.Remove(deleteGrant);
            db.Permissions.Add(new Permission { RoleId = role.Id, FunctionId = FunctionIds.BuoiDiemDanh, ActionId = ActionIds.ManageView });
            await db.SaveChangesAsync();
            await RequireBulkForbiddenAsync();

            var viewGrant = await db.Permissions.SingleAsync(p => p.RoleId == role.Id &&
                p.FunctionId == FunctionIds.NamHoc && p.ActionId == ActionIds.View);
            db.Permissions.Remove(viewGrant);
            db.Permissions.Add(deleteGrant);
            await db.SaveChangesAsync();
            await RequireBulkForbiddenAsync();
        });

        async Task RequireBulkForbiddenAsync()
        {
            foreach (var operation in new[] { "preview", "delete" })
            {
                using var deniedBulk = await SendAsync(client, HttpMethod.Post, $"/api/NamHoc/bulk/{operation}", csrf,
                    JsonContent.Create(new { ids = new[] { Guid.NewGuid() } }));
                await RequireStatus(deniedBulk, HttpStatusCode.Forbidden);
            }
        }
    }

    private static async Task VerifyProfileRoutesAsync(string controller, string resource, string templateId)
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var client = fixture.Client;
        var native = $"/api/{controller}";
        var legacy = $"{Catalog}/{resource}";
        var year = new NamHoc { TenNamHoc = "Năm kiểm thử", TuNgay = new(2026, 1, 1), DenNgay = new(2026, 12, 31) };
        var classRoom = new Lop { NamHocId = year.Id, TenLop = "Lớp kiểm thử", PhanNganh = PhanNganh.AuNhi };
        if (resource == "students")
            await fixture.RunInScopeAsync(async services =>
            {
                var db = services.GetRequiredService<AppDbContext>();
                db.AddRange(year, classRoom);
                await db.SaveChangesAsync();
            });
        using var login = await client.PostAsJsonAsync("/api/Auth/login",
            new { userName = CheckInApiFixture.UserName, password = CheckInApiFixture.Password });
        await RequireStatus(login, HttpStatusCode.OK);
        using var csrfResponse = await client.GetAsync(Root + "/auth/csrf");
        using var csrfBody = await CheckInApiFixture.ReadJson(csrfResponse);
        var csrf = csrfBody.RootElement.GetProperty("requestToken").GetString()!;
        var profile = new { tenThanh = "Maria", hoTenDem = "Nguyễn", ten = "An", ngaySinh = "2015-04-01", gioiTinh = Gender.Female, lopId = classRoom.Id };

        using var noCreateCsrf = await client.PostAsJsonAsync(native, profile);
        await RequireStatus(noCreateCsrf, HttpStatusCode.BadRequest);
        using var created = await SendAsync(client, HttpMethod.Post, native, csrf, JsonContent.Create(profile));
        await RequireStatus(created, HttpStatusCode.Created);
        using var createdJson = await CheckInApiFixture.ReadJson(created);
        var id = createdJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        Assert.Equal($"{native}/{id}", created.Headers.Location?.AbsolutePath);

        foreach (var alias in new[] { legacy, native + "/catalog" })
        {
            using var oldList = await client.GetAsync(alias);
            await RequireStatus(oldList, HttpStatusCode.NotFound);
            using var oldDetails = await client.GetAsync($"{alias}/{id}");
            await RequireStatus(oldDetails, HttpStatusCode.NotFound);
            using var oldCreate = await SendAsync(client, HttpMethod.Post, alias, csrf, JsonContent.Create(profile));
            await RequireStatus(oldCreate, HttpStatusCode.NotFound);
            using var oldUpdate = await SendAsync(client, HttpMethod.Put, $"{alias}/{id}", csrf, JsonContent.Create(profile));
            await RequireStatus(oldUpdate, HttpStatusCode.NotFound);
            using var oldDelete = await SendAsync(client, HttpMethod.Delete, $"{alias}/{id}", csrf);
            await RequireStatus(oldDelete, HttpStatusCode.NotFound);
        }

        var updated = profile with { ten = "Bình sửa" };
        using var noCsrf = await client.PutAsJsonAsync($"{native}/{id}", updated);
        await RequireStatus(noCsrf, HttpStatusCode.BadRequest);
        using var rejectedJson = await CheckInApiFixture.ReadJson(noCsrf);
        Assert.Equal("INVALID_CSRF", rejectedJson.RootElement.GetProperty("code").GetString());
        using var update = await SendAsync(client, HttpMethod.Put, $"{native}/{id}", csrf, JsonContent.Create(updated));
        await RequireStatus(update, HttpStatusCode.NoContent);

        using var details = await client.GetAsync(created.Headers.Location);
        await RequireStatus(details, HttpStatusCode.OK);
        using var detailsJson = await CheckInApiFixture.ReadJson(details);
        Assert.Equal("Bình sửa", detailsJson.RootElement.GetProperty("data").GetProperty("ten").GetString());

        var query = $"?templateId={templateId}" + (resource == "students" ? $"&namHocId={year.Id:D}" : "");
        foreach (var alias in new[] { legacy, native + "/catalog" })
        {
            using var oldTemplate = await client.GetAsync(alias + "/import/template" + query);
            await RequireStatus(oldTemplate, HttpStatusCode.NotFound);
            using var oldExport = await client.GetAsync(alias + "/export" + query);
            await RequireStatus(oldExport, HttpStatusCode.NotFound);
            using var oldPreview = await SendAsync(client, HttpMethod.Post, alias + "/import/validate" + query, csrf, File([1]));
            await RequireStatus(oldPreview, HttpStatusCode.NotFound);
            using var oldCommit = await SendAsync(client, HttpMethod.Post, alias + "/import" + query, csrf, File([1]), "removed-route");
            await RequireStatus(oldCommit, HttpStatusCode.NotFound);
        }

        using var template = await client.GetAsync(native + $"/import/template?templateId={templateId}");
        await RequireStatus(template, HttpStatusCode.OK);
        var workbook = await template.Content.ReadAsByteArrayAsync();
        foreach (var operation in new[] { "/import/validate", "/import" })
        {
            using var uploadWithoutCsrf = await client.PostAsync(native + operation + query, File(workbook));
            await RequireStatus(uploadWithoutCsrf, HttpStatusCode.BadRequest);
            using var invalidUploadJson = await CheckInApiFixture.ReadJson(uploadWithoutCsrf);
            Assert.Equal("INVALID_CSRF", invalidUploadJson.RootElement.GetProperty("code").GetString());
        }
        using var preview = await SendAsync(client, HttpMethod.Post, native + "/import/validate" + query, csrf, File(workbook));
        await RequireStatus(preview, HttpStatusCode.BadRequest);
        using var previewJson = await CheckInApiFixture.ReadJson(preview);
        Assert.Contains(previewJson.RootElement.GetProperty("errors").EnumerateArray(),
            error => error.GetProperty("message").GetString() == "Tệp Excel không có dòng dữ liệu.");
        using var export = await client.GetAsync(native + "/export" + query);
        await RequireStatus(export, HttpStatusCode.OK);

        using var noDeleteCsrf = await client.DeleteAsync($"{native}/{id}");
        await RequireStatus(noDeleteCsrf, HttpStatusCode.BadRequest);
        using var deleted = await SendAsync(client, HttpMethod.Delete, $"{native}/{id}", csrf);
        if (resource == "students")
        {
            await RequireStatus(deleted, HttpStatusCode.Conflict);
            using var deniedDeletion = await CheckInApiFixture.ReadJson(deleted);
            Assert.Equal("CATALOG_DELETE_BLOCKED", deniedDeletion.RootElement.GetProperty("code").GetString());

            using var filtered = await client.GetAsync($"{native}?yearId={year.Id:D}&classId={classRoom.Id:D}");
            await RequireStatus(filtered, HttpStatusCode.OK);
            using var filteredJson = await CheckInApiFixture.ReadJson(filtered);
            Assert.Equal(id, Assert.Single(filteredJson.RootElement.GetProperty("data").EnumerateArray()).GetProperty("id").GetGuid());
        }
        else
        {
            await RequireStatus(deleted, HttpStatusCode.NoContent);
        }

        var function = resource == "students" ? FunctionIds.ThieuNhi : FunctionIds.GiaoLyVien;
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            await db.Permissions.Where(grant => grant.FunctionId == function &&
                (grant.ActionId == ActionIds.View || grant.ActionId == ActionIds.Import)).ExecuteDeleteAsync();
        });
        using var nativeList = await client.GetAsync(native);
        await RequireStatus(nativeList, HttpStatusCode.OK);
        using var nativeImportDenied = await client.GetAsync(native + $"/import/template?templateId={templateId}");
        await RequireStatus(nativeImportDenied, HttpStatusCode.Forbidden);
    }

    [LocalDbExcelFact]
    public async Task CatalogCookieAndCsrfProtectCrud_AndExcelUsesVersionedWorkbook()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var client = fixture.Client;
        using var unauthorized = await client.GetAsync("/api/NamHoc");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        using var login = await client.PostAsJsonAsync("/api/Auth/login",
            new { userName = CheckInApiFixture.UserName, password = CheckInApiFixture.Password });
        await RequireStatus(login, HttpStatusCode.OK);
        using var csrfResponse = await client.GetAsync(Root + "/auth/csrf");
        await RequireStatus(csrfResponse, HttpStatusCode.OK);
        using var csrfBody = await CheckInApiFixture.ReadJson(csrfResponse);
        var csrf = csrfBody.RootElement.GetProperty("requestToken").GetString()!;

        var student = new ThieuNhi { Ten = "Thiếu nhi kiểm thử" };
        var catechist = new GiaoLyVien { Ten = "Giáo lý viên kiểm thử" };
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            db.AddRange(student, catechist);
            await db.SaveChangesAsync();
        });
        foreach (var (controller, resource, personId) in new[]
        {
            ("ThieuNhi", "students", student.Id),
            ("GiaoLyVien", "catechists", catechist.Id)
        })
        {
            var selection = new { ids = new[] { personId } };
            using var legacyPreview = await SendAsync(client, HttpMethod.Post, $"{Catalog}/{resource}/bulk/preview",
                csrf, JsonContent.Create(selection));
            using var shortPreview = await SendAsync(client, HttpMethod.Post, $"/api/{controller}/bulk/preview",
                csrf, JsonContent.Create(selection));
            await RequireStatus(legacyPreview, HttpStatusCode.OK);
            await RequireStatus(shortPreview, HttpStatusCode.OK);
            using var legacyPreviewBody = await CheckInApiFixture.ReadJson(legacyPreview);
            using var shortPreviewBody = await CheckInApiFixture.ReadJson(shortPreview);
            Assert.Equal(legacyPreviewBody.RootElement.GetRawText(), shortPreviewBody.RootElement.GetRawText());
            Assert.Equal(personId, Assert.Single(shortPreviewBody.RootElement.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
        }

        var year = new { tenNamHoc = "2027–2028", tuNgay = new DateOnly(2027, 9, 1), denNgay = new DateOnly(2028, 7, 1) };
        using var missingCsrf = await client.PostAsJsonAsync("/api/NamHoc", year);
        Assert.Equal(HttpStatusCode.BadRequest, missingCsrf.StatusCode);
        using var createdYear = await SendAsync(client, HttpMethod.Post, "/api/NamHoc", csrf, JsonContent.Create(year));
        await RequireStatus(createdYear, HttpStatusCode.Created);
        using var yearResult = await CheckInApiFixture.ReadJson(createdYear);
        var yearId = yearResult.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        using var yearDetails = await client.GetAsync(createdYear.Headers.Location);
        await RequireStatus(yearDetails, HttpStatusCode.OK);

        var query = $"templateId=003&namHocId={yearId:D}";
        var bytes = await ClassImportWorkbookAsync(client);

        using var preview = await SendAsync(client, HttpMethod.Post, "/api/Lop/import/validate?" + query, csrf, File(bytes));
        await RequireStatus(preview, HttpStatusCode.OK);
        using var previewResult = await CheckInApiFixture.ReadJson(preview);
        Assert.Equal(1, previewResult.RootElement.GetProperty("data").GetProperty("created").GetInt32());

        using var imported = await SendAsync(client, HttpMethod.Post, "/api/Lop/import?" + query,
            csrf, File(bytes), "catalog-excel-fixture");
        await RequireStatus(imported, HttpStatusCode.OK);
        using var replay = await SendAsync(client, HttpMethod.Post, "/api/Lop/import?" + query,
            csrf, File(bytes), "catalog-excel-fixture");
        await RequireStatus(replay, HttpStatusCode.OK);
        using var importedResult = await CheckInApiFixture.ReadJson(imported);
        using var replayResult = await CheckInApiFixture.ReadJson(replay);
        Assert.True(importedResult.RootElement.GetProperty("data").GetProperty("committed").GetBoolean());
        Assert.Equal(importedResult.RootElement.GetProperty("data").GetRawText(),
            replayResult.RootElement.GetProperty("data").GetRawText());
        using var classes = await client.GetAsync($"/api/Lop?namHocId={yearId:D}");
        await RequireStatus(classes, HttpStatusCode.OK);
        using var classJson = await CheckInApiFixture.ReadJson(classes);
        var id = Assert.Single(classJson.RootElement.GetProperty("data").EnumerateArray()).GetProperty("id").GetGuid();

        using var update = await SendAsync(client, HttpMethod.Put, $"/api/Lop/{id:D}", csrf,
            JsonContent.Create(new { tenLop = "Lớp đã sửa", phanNganh = PhanNganh.AuNhi, namHocId = yearId }));
        await RequireStatus(update, HttpStatusCode.NoContent);
        using var exported = await client.GetAsync("/api/Lop/export?" + query + "&phanNganh=AuNhi");
        await RequireStatus(exported, HttpStatusCode.OK);
        using var export = new XLWorkbook(new MemoryStream(await exported.Content.ReadAsByteArrayAsync()));
        Assert.Equal("Lớp đã sửa", export.Worksheet(1).Cell(5, 2).GetString());

        using var delete = await SendAsync(client, HttpMethod.Delete, $"/api/Lop/{id:D}", csrf);
        await RequireStatus(delete, HttpStatusCode.NoContent);
        using var missing = await client.GetAsync($"/api/Lop/{id:D}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [LocalDbExcelFact]
    public async Task ClassExcelImportsRequireCsrfBeforePreviewOrCommit()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var client = fixture.Client;
        await LoginAndGetCsrfAsync(client);
        var year = new NamHoc { TenNamHoc = "Năm thử CSRF Excel", TuNgay = new(2027, 1, 1), DenNgay = new(2027, 12, 31) };
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            db.NamHocs.Add(year);
            await db.SaveChangesAsync();
        });
        var bytes = await ClassImportWorkbookAsync(client);
        var query = $"?templateId=003&namHocId={year.Id:D}";

        using var preview = await client.PostAsync("/api/Lop/import/validate" + query, File(bytes));
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/Lop/import" + query) { Content = File(bytes) };
        request.Headers.Add("Idempotency-Key", "class-without-csrf");
        using var commit = await client.SendAsync(request);
        await RequireCsrfFailureAsync(preview);
        await RequireCsrfFailureAsync(commit);
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            Assert.False(await db.Lops.AnyAsync(row => row.NamHocId == year.Id));
        });
    }

    [LocalDbExcelFact]
    public async Task ClassExcelRejectsBothRetiredCatalogPrefixes()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var client = fixture.Client;
        var csrf = await LoginAndGetCsrfAsync(client);
        var year = new NamHoc { TenNamHoc = "Năm thử URL Excel", TuNgay = new(2027, 1, 1), DenNgay = new(2027, 12, 31) };
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            db.NamHocs.Add(year);
            await db.SaveChangesAsync();
        });
        var expiredRoutes = new (HttpMethod Method, string Suffix)[]
        {
            (HttpMethod.Get, "/import/template"),
            (HttpMethod.Post, "/import/validate"),
            (HttpMethod.Post, "/import"),
            (HttpMethod.Get, "/export")
        };
        var responses = new List<(string Path, HttpStatusCode Status)>();
        foreach (var prefix in new[] { Catalog + "/classes", "/api/Lop/catalog" })
        {
            foreach (var (method, suffix) in expiredRoutes)
            {
                var path = prefix + suffix + $"?templateId=003&yearId={year.Id:D}";
                using var response = await SendAsync(client, method, path, csrf,
                    method == HttpMethod.Post ? File([1]) : null, "removed-class-excel-route");
                responses.Add(($"{method} {prefix}{suffix}", response.StatusCode));
            }
        }

        Assert.All(responses, result => Assert.True(result.Status == HttpStatusCode.NotFound,
            $"{result.Path}: HTTP {(int)result.Status}, expected 404."));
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
        using var firstBefore = await fixture.Client.GetAsync($"/api/Lop/{first.Id:D}");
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

    [LocalDbExcelFact]
    public async Task ClassSingleDeleteBlocksAttendanceHistoryAndEnrollment()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var year = new NamHoc { TenNamHoc = "Năm bảo vệ lớp", TuNgay = new(2030, 1, 1), DenNgay = new(2030, 12, 31) };
        var withAttendance = new Lop { NamHocId = year.Id, TenLop = "Lớp có buổi", PhanNganh = PhanNganh.AuNhi };
        var withEnrollment = new Lop { NamHocId = year.Id, TenLop = "Lớp có ghi danh", PhanNganh = PhanNganh.AuNhi };
        var child = new ThieuNhi { Ten = "Thiếu nhi" };
        var start = new DateTimeOffset(2030, 1, 2, 1, 0, 0, TimeSpan.Zero);
        var enrollment = GhiDanh.Create(child.Id, withEnrollment, start.UtcDateTime);
        var attendance = new AttendanceSession
        {
            YearId = year.Id, ClassId = withAttendance.Id, ClassName = withAttendance.TenLop, Date = new(2030, 1, 2),
            OpensAtUtc = start, ClosesAtUtc = start.AddHours(1), StudentAttendanceEnabled = true
        };
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            db.AddRange(year, withAttendance, withEnrollment, child, enrollment, attendance);
            await db.SaveChangesAsync();
        });
        var csrf = await LoginAndGetCsrfAsync(fixture.Client);

        foreach (var id in new[] { withEnrollment.Id, withAttendance.Id })
        {
            using var blocked = await SendAsync(fixture.Client, HttpMethod.Delete, $"/api/Lop/{id:D}", csrf);
            await RequireStatus(blocked, HttpStatusCode.Conflict);
            using var body = await CheckInApiFixture.ReadJson(blocked);
            Assert.Equal("CATALOG_DELETE_BLOCKED", body.RootElement.GetProperty("code").GetString());
        }

        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            Assert.Equal(2, await db.Lops.CountAsync(row => row.NamHocId == year.Id));
            Assert.True(await db.GhiDanhs.AnyAsync(row => row.LopId == withEnrollment.Id && row.ThieuNhiId == child.Id));
            Assert.True(await db.AttendanceSessions.AnyAsync(row => row.ClassId == withAttendance.Id));
        });
    }

    private static async Task<byte[]> ClassImportWorkbookAsync(HttpClient client)
    {
        using var template = await client.GetAsync("/api/Lop/import/template?templateId=003");
        await RequireStatus(template, HttpStatusCode.OK);
        var templateBytes = await template.Content.ReadAsByteArrayAsync();
        using var workbook = new XLWorkbook(new MemoryStream(templateBytes));
        workbook.Worksheet(1).Cell(5, 1).Value = "Ấu Nhi";
        workbook.Worksheet(1).Cell(5, 2).Value = "Lớp nhập";
        return ExcelWorkbookEdits.Save(workbook, templateBytes);
    }

    private static MultipartFormDataContent File(byte[] content)
    {
        var body = new MultipartFormDataContent();
        body.Add(new ByteArrayContent(content), "file", "fixture.xlsx");
        return body;
    }

    private static async Task<string> LoginAndGetCsrfAsync(HttpClient client, string userName = CheckInApiFixture.UserName)
    {
        using var login = await client.PostAsJsonAsync("/api/Auth/login", new { userName, password = CheckInApiFixture.Password });
        await RequireStatus(login, HttpStatusCode.OK);
        using var token = await client.GetAsync(Root + "/auth/csrf");
        await RequireStatus(token, HttpStatusCode.OK);
        using var tokenJson = await CheckInApiFixture.ReadJson(token);
        return tokenJson.RootElement.GetProperty("requestToken").GetString()!;
    }

    private static async Task RequireCsrfFailureAsync(HttpResponseMessage response)
    {
        await RequireStatus(response, HttpStatusCode.BadRequest);
        using var body = await CheckInApiFixture.ReadJson(response);
        Assert.Equal("INVALID_CSRF", body.RootElement.GetProperty("code").GetString());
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
