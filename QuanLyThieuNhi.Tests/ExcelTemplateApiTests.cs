using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Controllers;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Installers;
using QuanLyThieuNhi.Middleware;
using QuanLyThieuNhi.Persistence;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class ExcelTemplateApiTests
{
    [LocalDbExcelFact]
    public async Task RequiresTemplateIdAcrossRoutes()
    {
        await using var fixture = await Fixture.StartAsync();
        foreach (var catalog in new[] { "Lop", "GiaoLyVien", "ThieuNhi" })
        {
            var year = catalog == "GiaoLyVien" ? "" : $"?namHocId={fixture.YearId}";
            foreach (var path in new[] { "import/template", "export" })
            {
                using var response = await fixture.Client.GetAsync($"api/{catalog}/{path}" + (path == "export" ? year : ""));
                Assert.True(response.StatusCode == HttpStatusCode.BadRequest, $"{catalog}/{path}: {response.StatusCode}");
            }
            foreach (var path in new[] { "import/validate", "import" })
            {
                using var response = await Upload(fixture.Client, $"api/{catalog}/{path}{year}", OldWorkbook());
                Assert.True(response.StatusCode == HttpStatusCode.BadRequest, $"{catalog}/{path}: {response.StatusCode}");
            }
        }
    }

    [LocalDbExcelFact]
    public async Task WrongResourceReturns404AndImportExportResolveIndependently()
    {
        await using var fixture = await Fixture.StartAsync();
        using var wrong = await fixture.Client.GetAsync("api/GiaoLyVien/import/template?templateId=002");
        Assert.Equal(HttpStatusCode.NotFound, wrong.StatusCode);

        using var imported = await fixture.Client.GetAsync("api/GiaoLyVien/import/template?templateId=001");
        using var exported = await fixture.Client.GetAsync("api/GiaoLyVien/export?templateId=001");
        Assert.Equal(HttpStatusCode.OK, imported.StatusCode);
        Assert.Equal(HttpStatusCode.OK, exported.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", exported.Content.Headers.ContentType?.MediaType);
        Assert.True(exported.Headers.CacheControl?.NoStore);
        using var wrongDirection = await Upload(fixture.Client, "api/GiaoLyVien/import/validate?templateId=001",
            await exported.Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.Conflict, wrongDirection.StatusCode);

        await fixture.Db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM ExcelTemplates WHERE TemplateId = {"001"} AND Direction = {0}");
        using var importWithoutDefinition = await fixture.Client.GetAsync("api/GiaoLyVien/import/template?templateId=001");
        using var stillExported = await fixture.Client.GetAsync("api/GiaoLyVien/export?templateId=001");
        Assert.Equal(HttpStatusCode.NotFound, importWithoutDefinition.StatusCode);
        Assert.Equal(HttpStatusCode.OK, stillExported.StatusCode);
    }

    [LocalDbExcelFact]
    public async Task StaleWorkbookReturns409WithDownloadInstruction()
    {
        await using var fixture = await Fixture.StartAsync();
        foreach (var path in new[] { "import/validate", "import" })
        {
            using var response = await Upload(fixture.Client, $"api/GiaoLyVien/{path}?templateId=001", OldWorkbook());
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            using var data = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync());
            Assert.Contains("tải", data.RootElement.GetProperty("errors")[0].GetProperty("message").GetString()!.ToLowerInvariant());
        }

        Assert.Empty(await fixture.Db.GiaoLyViens.ToListAsync());
        Assert.Empty(await fixture.Db.ExcelImportReceipts.ToListAsync());
    }

    [LocalDbExcelFact]
    public async Task ExportChildUsesEnrollmentOfRequestedYear_AndPreservesExistingChildPermission()
    {
        await using var fixture = await Fixture.StartAsync();
        var earlierYear = new NamHoc { TenNamHoc = "2024", TuNgay = new(2024, 1, 1), DenNgay = new(2024, 12, 31) };
        var earlierClass = new Lop { NamHocId = earlierYear.Id, PhanNganh = PhanNganh.AuNhi, TenLop = "Lớp năm 2024" };
        var currentClass = new Lop { NamHocId = fixture.YearId, PhanNganh = PhanNganh.AuNhi, TenLop = "Lớp năm 2026" };
        var child = new ThieuNhi { TenThanh = "Maria", HoTenDem = "Nguyễn", Ten = "An", NgaySinh = new(2016, 8, 4) };
        fixture.Db.AddRange(earlierYear, earlierClass, currentClass, child,
            GhiDanh.Create(child.Id, earlierClass, DateTime.UtcNow),
            GhiDanh.Create(child.Id, currentClass, DateTime.UtcNow));
        await fixture.Db.SaveChangesAsync();

        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/ThieuNhi/export?templateId=002&namHocId={earlierYear.Id}");
        request.Headers.Add("Test-Permission", $"{FunctionIds.ThieuNhi}:{ActionIds.Export}");
        using var response = await fixture.Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var workbook = new XLWorkbook(new MemoryStream(await response.Content.ReadAsByteArrayAsync()));
        var sheet = workbook.Worksheet(1);
        Assert.Contains(sheet.Row(5).CellsUsed(), cell => cell.GetString() == "Lớp năm 2024");
        Assert.DoesNotContain(sheet.CellsUsed(), cell => cell.GetString() == "Lớp năm 2026");
    }

    [LocalDbExcelFact]
    public async Task MigrationSeedsAllPackagedActiveRevisions()
    {
        await using var fixture = await Fixture.StartAsync();
        var rows = await fixture.Db.Database.SqlQueryRaw<TemplateRegistration>(
            "SELECT Direction, Resource, TemplateId, Version, Hash FROM dbo.ExcelTemplates").ToListAsync();
        Assert.Equal(6, rows.Count);
        foreach (var source in new[] { ("Lop", "003", 0), ("GiaoLyVien", "001", 1), ("ThieuNhi", "002", 2) })
        {
            foreach (var (direction, directionId, endpoint) in new[] { ("Import", 0, "import/template"), ("Export", 1, "export") })
            {
                var record = Assert.Single(rows, row => row.Resource == source.Item3 && row.Direction == directionId);
                Assert.Equal(source.Item2, record.TemplateId);
                Assert.Equal(1, record.Version);
                Assert.Matches("^[0-9A-F]{64}$", record.Hash);

                var query = $"templateId={source.Item2}" + (direction == "Export" && source.Item1 != "GiaoLyVien" ? $"&namHocId={fixture.YearId}" : "");
                using var response = await fixture.Client.GetAsync($"api/{source.Item1}/{endpoint}?{query}");
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                using var zip = new System.IO.Compression.ZipArchive(new MemoryStream(await response.Content.ReadAsByteArrayAsync()));
                using var custom = zip.GetEntry("docProps/custom.xml")!.Open();
                var properties = System.Xml.Linq.XDocument.Load(custom).Root!.Elements().ToDictionary(
                    property => (string)property.Attribute("name")!, property => property.Value);
                Assert.Equal(record.Hash, properties["ExcelTemplateHash"]);
            }
        }
    }

    [LocalDbExcelFact]
    public async Task DeployedXmlHashMismatchFailsClosed()
    {
        await using var fixture = await Fixture.StartAsync();
        await fixture.Db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE ExcelTemplates SET Hash = {new string('0', 64)} WHERE TemplateId = {"001"}");
        using var response = await fixture.Client.GetAsync("api/GiaoLyVien/import/template?templateId=001");
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
    }

    [LocalDbExcelFact]
    public async Task SameRevisionRetryReturnsReceiptButStaleFileIsRejectedFirst()
    {
        await using var fixture = await Fixture.StartAsync();
        using var template = await fixture.Client.GetAsync("api/GiaoLyVien/import/template?templateId=001");
        Assert.Equal(HttpStatusCode.OK, template.StatusCode);
        var original = await template.Content.ReadAsByteArrayAsync();
        using var book = new XLWorkbook(new MemoryStream(original));
        var sheet = book.Worksheet(1);
        var columns = sheet.Row(4).CellsUsed().ToDictionary(cell => cell.GetString(), cell => cell.Address.ColumnNumber);
        sheet.Cell(5, columns["Tên thánh"]).SetValue("Maria");
        sheet.Cell(5, columns["Họ tên đệm"]).SetValue("Nguyễn");
        sheet.Cell(5, columns["Tên"]).SetValue("An");
        sheet.Cell(5, columns["Ngày sinh"]).SetValue(new DateTime(1995, 7, 3));
        sheet.Cell(5, columns["Giới tính"]).SetValue("Nữ");
        var bytes = ExcelWorkbookEdits.Save(book, original);
        const string route = "api/GiaoLyVien/import?templateId=001";
        using var initial = await Upload(fixture.Client, route, bytes);
        using var replay = await Upload(fixture.Client, route, bytes);
        Assert.Equal(HttpStatusCode.OK, initial.StatusCode);
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        using var initialReport = JsonDocument.Parse(await initial.Content.ReadAsByteArrayAsync());
        using var replayReport = JsonDocument.Parse(await replay.Content.ReadAsByteArrayAsync());
        Assert.Equal(1, initialReport.RootElement.GetProperty("data").GetProperty("created").GetInt32());
        Assert.Equal(initialReport.RootElement.GetProperty("data").GetRawText(), replayReport.RootElement.GetProperty("data").GetRawText());

        using var staleWorkbook = new XLWorkbook(new MemoryStream(bytes));
        var staleFile = ExcelWorkbookEdits.Save(staleWorkbook, bytes, "ExcelTemplateVersion", "0");
        using var stale = await Upload(fixture.Client, route, staleFile);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        using var staleReport = JsonDocument.Parse(await stale.Content.ReadAsByteArrayAsync());
        Assert.Contains("tải", staleReport.RootElement.GetProperty("errors")[0].GetProperty("message").GetString()!.ToLowerInvariant());
        Assert.Equal(1, await fixture.Db.GiaoLyViens.CountAsync());
        Assert.Equal(1, await fixture.Db.ExcelImportReceipts.CountAsync());
    }

    [LocalDbExcelFact]
    public async Task CatalogRevisionOverridesPriorSuccessfulReceipt()
    {
        var definitions = new ActiveTestDefinition(TeacherDefinition());
        await using var fixture = await Fixture.StartAsync(services => services.AddSingleton<IExcelTemplateDefinitions>(definitions));
        var file = await FilledTeacherWorkbook(fixture.Client);
        const string route = "api/GiaoLyVien/import?templateId=001";
        using var first = await Upload(fixture.Client, route, file);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var newRevision = definitions.Current.Revision with { Version = 2, Hash = new string('B', 64) };
        definitions.Current = definitions.Current with { Revision = newRevision };
        await SetTeacherImportRevision(fixture.Db, newRevision);
        using var replay = await Upload(fixture.Client, route, file);
        Assert.Equal(HttpStatusCode.Conflict, replay.StatusCode);
        using var body = JsonDocument.Parse(await replay.Content.ReadAsByteArrayAsync());
        Assert.Contains("tải", body.RootElement.GetProperty("errors")[0].GetProperty("message").GetString()!.ToLowerInvariant());

        Assert.Equal(1, await fixture.Db.GiaoLyViens.CountAsync());
        Assert.Equal(1, await fixture.Db.ExcelImportReceipts.CountAsync());
    }

    [LocalDbExcelFact]
    public async Task ReplaceKeepsOmittedEmailButClearsBlankDeclaredPhone()
    {
        var original = TeacherDefinition();
        var newRevision = original.Revision with { Version = 2, Hash = new string('C', 64) };
        var definitions = new ActiveTestDefinition(original with
        {
            Revision = newRevision,
            Fields = original.Fields.Where(field => field.FieldName != "Email").ToArray()
        });
        await using var fixture = await Fixture.StartAsync(services => services.AddSingleton<IExcelTemplateDefinitions>(definitions));
        await SetTeacherImportRevision(fixture.Db, newRevision);
        var past = new DateTime(2022, 4, 3);
        var existing = new GiaoLyVien
        {
            TenThanh = "Maria", HoTenDem = "Nguyễn", Ten = "Linh", NgaySinh = new(1995, 7, 3),
            Email = "old@example.org", SoDienThoai = "0912345678", CreatedAt = past
        };
        fixture.Db.GiaoLyViens.Add(existing);
        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var workbook = await FilledTeacherWorkbook(fixture.Client, existing.Id);
        using var response = await Upload(fixture.Client, "api/GiaoLyVien/import?templateId=001&mode=Replace", workbook);
        var responseBody = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, responseBody);
        var result = await fixture.Db.GiaoLyViens.AsNoTracking().SingleAsync();
        Assert.Equal(existing.Id, result.Id);
        Assert.Equal("An", result.Ten);
        Assert.Equal("old@example.org", result.Email);
        Assert.Equal(string.Empty, result.SoDienThoai);
        Assert.Equal(past, result.CreatedAt);
        Assert.True(result.UpdatedAt > past);
    }

    private static ExcelTemplateDefinition TeacherDefinition() =>
        (ExcelTemplateDefinition)ExcelTemplateDefinitionTests.GetPackagedDefinition("Import", "GiaoLyVien", "001");

    private static Task<int> SetTeacherImportRevision(AppDbContext db, ExcelTemplateRevision revision) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE ExcelTemplates SET Version = {revision.Version}, Hash = {revision.Hash} WHERE TemplateId = {revision.Key.TemplateId} AND Direction = {(int)revision.Key.Direction} AND Resource = {(int)revision.Key.Resource}");

    private static async Task<byte[]> FilledTeacherWorkbook(HttpClient client, Guid? id = null)
    {
        using var template = await client.GetAsync("api/GiaoLyVien/import/template?templateId=001");
        Assert.Equal(HttpStatusCode.OK, template.StatusCode);
        var original = await template.Content.ReadAsByteArrayAsync();
        using var book = new XLWorkbook(new MemoryStream(original));
        var sheet = book.Worksheet(1);
        var columns = sheet.Row(4).CellsUsed().ToDictionary(cell => cell.GetString(), cell => cell.Address.ColumnNumber);
        if (id is not null)
            sheet.Cell(5, columns["ID"]).SetValue(id.Value.ToString("D"));
        sheet.Cell(5, columns["Tên thánh"]).SetValue("Maria");
        sheet.Cell(5, columns["Họ tên đệm"]).SetValue("Nguyễn");
        sheet.Cell(5, columns["Tên"]).SetValue("An");
        sheet.Cell(5, columns["Ngày sinh"]).SetValue(new DateTime(1995, 7, 3));
        sheet.Cell(5, columns["Giới tính"]).SetValue("Nữ");
        return ExcelWorkbookEdits.Save(book, original);
    }

    private sealed class ActiveTestDefinition(ExcelTemplateDefinition initial) : IExcelTemplateDefinitions
    {
        public ExcelTemplateDefinition Current { get; set; } = initial;

        public ExcelTemplateDefinition Get(ExcelTemplateKey key) =>
            key == Current.Revision.Key ? Current : throw new InvalidOperationException($"Unexpected template key {key}");
    }

    private static byte[] OldWorkbook()
    {
        using var book = new XLWorkbook();
        book.AddWorksheet("Dữ liệu").Cell(1, 1).SetValue("Mẫu cũ");
        using var stream = new MemoryStream();
        book.SaveAs(stream);
        return stream.ToArray();
    }

    private static async Task<HttpResponseMessage> Upload(HttpClient client, string path, byte[] bytes)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent(bytes), "file", "template.xlsx");
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = content };
        request.Headers.Add("Idempotency-Key", "fixture");
        using var csrf = await client.GetAsync("/api/checkin-ops/auth/csrf");
        csrf.EnsureSuccessStatusCode();
        using var token = await CheckInApiFixture.ReadJson(csrf);
        request.Headers.Add("X-CSRF-TOKEN", token.RootElement.GetProperty("requestToken").GetString());
        return await client.SendAsync(request);
    }

    public sealed record TemplateRegistration(int Direction, int Resource, string TemplateId, int Version, string Hash);

    private sealed class Fixture(WebApplication app, AsyncServiceScope scope, HttpClient client, AppDbContext db, Guid yearId)
        : IAsyncDisposable
    {
        public HttpClient Client => client;
        public AppDbContext Db => db;
        public Guid YearId => yearId;

        public static async Task<Fixture> StartAsync(Action<IServiceCollection>? configureServices = null)
        {
            var builder = WebApplication.CreateBuilder();
            builder.Logging.ClearProviders();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Configuration["SQLConfiguration:ConnectionString"] =
                $@"Server=(localdb)\MSSQLLocalDB;Database=ExcelXmlApiTests_{Guid.NewGuid():N};Integrated Security=true;TrustServerCertificate=true";
            builder.Services.InstallServicesInAssembly(builder.Configuration);
            builder.Services.AddControllers().AddApplicationPart(typeof(LopController).Assembly);
            builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
            builder.Services.AddScoped<CheckInOpsAntiforgery>();
            builder.Services.AddExceptionHandler<ApiExceptionHandler>();
            builder.Services.AddProblemDetails();
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<IPermissionService, FeaturePermission>();
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = "Test";
                options.DefaultChallengeScheme = "Test";
                options.DefaultForbidScheme = "Test";
            }).AddScheme<AuthenticationSchemeOptions, FixtureAuthentication>("Test", _ => { });
            configureServices?.Invoke(builder.Services);
            var host = builder.Build();
            host.UseExceptionHandler();
            host.UseAuthentication();
            host.UseAuthorization();
            host.MapControllers();
            var scope = host.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            try
            {
                await db.Database.MigrateAsync();
                var year = new NamHoc { TenNamHoc = "2026", TuNgay = new(2026, 1, 1), DenNgay = new(2026, 12, 31) };
                db.NamHocs.Add(year);
                await db.SaveChangesAsync();
                await host.StartAsync();
                var addresses = host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
                return new(host, scope, new HttpClient { BaseAddress = new Uri(addresses.Addresses.Single()) }, db, year.Id);
            }
            catch
            {
                await db.Database.EnsureDeletedAsync();
                await scope.DisposeAsync();
                await host.DisposeAsync();
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            client.Dispose();
            await app.StopAsync();
            try { await db.Database.EnsureDeletedAsync(); }
            finally
            {
                await scope.DisposeAsync();
                await app.DisposeAsync();
            }
        }
    }

    private sealed class FeaturePermission(IHttpContextAccessor contexts) : IPermissionService
    {
        public Task<bool> HasPermissionAsync(Guid userId, string functionId, string actionId, CancellationToken ct)
        {
            var provided = contexts.HttpContext?.Request.Headers["Test-Permission"].FirstOrDefault();
            return Task.FromResult(provided is null || provided == $"{functionId}:{actionId}");
        }

        public Task<IReadOnlyCollection<string>> GetPermissionAsync(Guid userId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyCollection<string>>([]);
    }

    private sealed class FixtureAuthentication(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        private static readonly Guid Subject = Guid.NewGuid();

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var identity = new ClaimsIdentity([new(ClaimTypes.NameIdentifier, Subject.ToString())], Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }
}
