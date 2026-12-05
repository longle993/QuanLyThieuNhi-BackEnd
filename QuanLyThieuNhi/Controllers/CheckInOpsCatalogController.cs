using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Commands.CheckInOps;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Application.Commands.LopCommand.CreateLop;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.GhiDanh;
using QuanLyThieuNhi.Application.Queries.Lop;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

[Route("api/checkin-ops/catalog-admin")]
[Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
[ServiceFilter(typeof(CheckInOpsAccess))]
[ServiceFilter(typeof(CheckInOpsAntiforgery))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CheckInOpsCatalogController(IAuthorizationService authorization) : BaseController
{
    [HttpGet("years")]
    [Permission(FunctionIds.NamHoc, ActionIds.View)]
    public Task<IReadOnlyList<NamHocDto>> ListYearRecords(CancellationToken ct) =>
        SendAsync(new RequestGetNamHocList().ToRequest(), ct);

    [HttpGet("years/{id:guid}")]
    [Permission(FunctionIds.NamHoc, ActionIds.View)]
    public Task<NamHocDto> GetYear(Guid id, CancellationToken ct) =>
        SendAsync(new RequestGetNamHocById(id).ToRequest(), ct);

    [HttpPost("years")]
    [Permission(FunctionIds.NamHoc, ActionIds.Create)]
    public async Task<IActionResult> CreateYear(RequestCreateNamHoc body, CancellationToken ct)
    {
        var id = await SendAsync(body.ToRequest(), ct);
        return CreatedAtAction(nameof(GetYear), new { id }, new { id });
    }

    [HttpPut("years/{id:guid}")]
    [Permission(FunctionIds.NamHoc, ActionIds.Update)]
    public Task<IActionResult> UpdateYear(Guid id, UpdateNamHocBody body, CancellationToken ct) =>
        Handler(new RequestUpdateNamHoc(id, body), ct);

    [HttpDelete("years/{id:guid}")]
    [Permission(FunctionIds.NamHoc, ActionIds.Delete)]
    public Task<IActionResult> DeleteYear(Guid id, CancellationToken ct) =>
        DeleteOne(CatalogKind.Years, id, ct);

    [HttpGet("classes")]
    [Permission(FunctionIds.Lop, ActionIds.View)]
    public Task<IReadOnlyList<LopDto>> ListClassRecords([FromQuery] Guid? yearId, CancellationToken ct) =>
        SendAsync(new RequestGetLopList(yearId).ToRequest(), ct);

    [HttpGet("classes/{id:guid}")]
    [Permission(FunctionIds.Lop, ActionIds.View)]
    public async Task<LopDto> GetClass(Guid id, CancellationToken ct) =>
        await SendAsync(new GetLopByIdQuery(id), ct)
            ?? throw new AndroidFailure(404, "NOT_FOUND", "Không tìm thấy lớp.");

    [HttpPost("classes")]
    [Permission(FunctionIds.Lop, ActionIds.Create)]
    public async Task<IActionResult> CreateClass(RequestCreateLopDto body, CancellationToken ct)
    {
        var id = await SendAsync(new CatalogCreateClass(body).ToRequest(), ct);
        return CreatedAtAction(nameof(GetClass), new { id }, new { id });
    }

    [HttpPut("classes/{id:guid}")]
    [Permission(FunctionIds.Lop, ActionIds.Update)]
    public Task<IActionResult> UpdateClass(Guid id, UpdateLopBody body, CancellationToken ct) =>
        Handler(new RequestUpdateLop(id, body), ct);

    [HttpDelete("classes/{id:guid}")]
    [Permission(FunctionIds.Lop, ActionIds.Delete)]
    public Task<IActionResult> DeleteClass(Guid id, CancellationToken ct) =>
        DeleteOne(CatalogKind.Classes, id, ct);

    [HttpGet("students")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.View)]
    public async Task<IReadOnlyList<ThieuNhiDto>> ListStudents([FromQuery] Guid? yearId, [FromQuery] Guid? classId, CancellationToken ct)
    {
        if (classId.HasValue && !yearId.HasValue)
            throw new AndroidFailure(400, "VALIDATION_ERROR", "Cần chọn năm học của lớp.");

        var people = await SendAsync(new RequestGetThieuNhiList().ToRequest(), ct);
        if (!yearId.HasValue)
            return people;
        var enrolled = (await SendAsync(new GetGhiDanhListQuery(yearId, classId), ct))
            .ToDictionary(row => row.ThieuNhiId, row => row.LopId);
        return people.Where(person => enrolled.ContainsKey(person.Id))
            .Select(person => person with { LopId = enrolled[person.Id] }).ToArray();
    }

    [HttpGet("students/{id:guid}")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.View)]
    public Task<ThieuNhiDto> GetStudent(Guid id, CancellationToken ct) =>
        SendAsync(new RequestGetThieuNhiById(id).ToRequest(), ct);

    [HttpPost("students")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Create)]
    public async Task<IActionResult> CreateStudent(ThieuNhiBody body, CancellationToken ct)
    {
        var id = await SendAsync(new RequestCreateThieuNhi(body).ToRequest(), ct);
        return CreatedAtAction(nameof(GetStudent), new { id }, new { id });
    }

    [HttpPut("students/{id:guid}")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Update)]
    public Task<IActionResult> UpdateStudent(Guid id, ThieuNhiBody body, CancellationToken ct) =>
        Handler(new RequestUpdateThieuNhi(id, body), ct);

    [HttpDelete("students/{id:guid}")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Delete)]
    public Task<IActionResult> DeleteStudent(Guid id, CancellationToken ct) =>
        DeleteOne(CatalogKind.Students, id, ct);

    [HttpGet("catechists")]
    [Permission(FunctionIds.GiaoLyVien, ActionIds.View)]
    public Task<IReadOnlyList<GiaoLyVienListItemDto>> ListCatechistRecords(CancellationToken ct) =>
        SendAsync(new RequestGetGiaoLyVienList().ToRequest(), ct);

    [HttpGet("catechists/{id:guid}")]
    [Permission(FunctionIds.GiaoLyVien, ActionIds.View)]
    public async Task<GiaoLyVienDto> GetCatechist(Guid id, CancellationToken ct) =>
        await SendAsync(new RequestGetGiaoLyVienById { Id = id }.ToRequest(), ct) ?? throw new AndroidFailure(404, "NOT_FOUND", "Không tìm thấy giáo lý viên.");

    [HttpPost("catechists")]
    [Permission(FunctionIds.GiaoLyVien, ActionIds.Create)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    public async Task<IActionResult> CreateCatechist(RequestCreateGiaoLyVien body, CancellationToken ct)
    {
        var id = await SendAsync(body.ToRequest(), ct);
        return CreatedAtAction(nameof(GetCatechist), new { id }, new { id });
    }

    [HttpPut("catechists/{id:guid}")]
    [Permission(FunctionIds.GiaoLyVien, ActionIds.Update)]
    public Task<IActionResult> UpdateCatechist(Guid id, UpdateGiaoLyVienBody body, CancellationToken ct) =>
        Handler(new RequestUpdateGiaoLyVien(id, body), ct);

    [HttpDelete("catechists/{id:guid}")]
    [Permission(FunctionIds.GiaoLyVien, ActionIds.Delete)]
    public Task<IActionResult> DeleteCatechist(Guid id, CancellationToken ct) =>
        DeleteOne(CatalogKind.Catechists, id, ct);

    [HttpPost("{catalog}/bulk/preview")]
    public async Task<CatalogDeletePreview> PreviewDelete(string catalog, CatalogDeleteBody body, CancellationToken ct)
    {
        var descriptor = DeleteCatalog(catalog);
        await RequirePermission(descriptor.Function, ActionIds.View);
        await RequirePermission(descriptor.Function, ActionIds.Delete);
        return await SendAsync(new PreviewCatalogDelete(descriptor.Kind, body.Ids), ct);
    }

    [HttpPost("{catalog}/bulk/delete")]
    public async Task<IActionResult> DeleteBulk(string catalog, CatalogDeleteBody body, CancellationToken ct)
    {
        var descriptor = DeleteCatalog(catalog);
        await RequirePermission(descriptor.Function, ActionIds.View);
        await RequirePermission(descriptor.Function, ActionIds.Delete);
        await SendAsync(new DeleteCatalogItems(descriptor.Kind, body.Ids), ct);
        return NoContent();
    }

    public sealed record CatalogDeleteBody(Guid[] Ids);

    private static (CatalogKind Kind, string Function) DeleteCatalog(string catalog) => catalog switch
    {
        "years" => (CatalogKind.Years, FunctionIds.NamHoc),
        "classes" => (CatalogKind.Classes, FunctionIds.Lop),
        "students" => (CatalogKind.Students, FunctionIds.ThieuNhi),
        "catechists" => (CatalogKind.Catechists, FunctionIds.GiaoLyVien),
        _ => throw new AndroidFailure(404, "NOT_FOUND", "Danh mục không tồn tại.")
    };

    private async Task<IActionResult> DeleteOne(CatalogKind kind, Guid id, CancellationToken ct)
    {
        await SendAsync(new DeleteCatalogItems(kind, [id]), ct);
        return NoContent();
    }

    [HttpGet("{catalog}/import/template")]
    public async Task<IActionResult> ImportTemplate(string catalog, [FromQuery] string templateId, CancellationToken ct)
    {
        var descriptor = ExcelCatalog(catalog);
        await RequirePermission(descriptor.Function, ActionIds.Import);
        return await DownloadExcel(descriptor.Resource, templateId, null, ct);
    }

    [HttpGet("{catalog}/export")]
    public async Task<IActionResult> Export(string catalog, [FromQuery] string templateId, [FromQuery] Guid? yearId,
        [FromQuery] Guid? classId, [FromQuery] PhanNganh? phanNganh, [FromQuery] UserStatus? status, CancellationToken ct)
    {
        var descriptor = ExcelCatalog(catalog);
        await RequirePermission(descriptor.Function, ActionIds.Export);
        return await DownloadExcel(descriptor.Resource, templateId, new ExcelExportFilter(yearId, phanNganh, classId, status), ct);
    }

    [HttpPost("{catalog}/import/validate")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ExcelRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ExcelFileLimit)]
    public Task<ActionResult<ApiResult<ExcelReport>>> ValidateImport(string catalog, IFormFile file,
        [FromQuery] string templateId, [FromQuery] Guid? yearId, CancellationToken ct, [FromQuery] ExcelMode mode = ExcelMode.Skip) =>
        RunImport(catalog, file, templateId, yearId, mode, false, null, ct);

    [HttpPost("{catalog}/import")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ExcelRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ExcelFileLimit)]
    public Task<ActionResult<ApiResult<ExcelReport>>> CommitImport(string catalog, IFormFile file,
        [FromQuery] string templateId, [FromQuery] Guid? yearId, [FromHeader(Name = "Idempotency-Key")] string idempotencyKey,
        CancellationToken ct, [FromQuery] ExcelMode mode = ExcelMode.Skip) =>
        RunImport(catalog, file, templateId, yearId, mode, true, idempotencyKey, ct);

    private async Task<ActionResult<ApiResult<ExcelReport>>> RunImport(string catalog, IFormFile file, string templateId,
        Guid? yearId, ExcelMode mode, bool commit, string? idempotencyKey, CancellationToken ct)
    {
        var descriptor = ExcelCatalog(catalog);
        await RequirePermission(descriptor.Function, ActionIds.Import);
        return await ImportExcel(descriptor.Resource, descriptor.Function, templateId, yearId, mode, file, commit, idempotencyKey, ct);
    }

    private async Task RequirePermission(string function, string action)
    {
        var policy = PermissionAttribute.GetPolicyName(function, action, allowActiveAdmin: false);
        if (!(await authorization.AuthorizeAsync(User, HttpContext, policy)).Succeeded)
            throw AndroidFailure.Forbidden();
    }

    private static (ExcelResource Resource, string Function) ExcelCatalog(string catalog) => catalog switch
    {
        "classes" => (ExcelResource.Lop, FunctionIds.Lop),
        "students" => (ExcelResource.ThieuNhi, FunctionIds.ThieuNhi),
        "catechists" => (ExcelResource.GiaoLyVien, FunctionIds.GiaoLyVien),
        _ => throw new AndroidFailure(404, "NOT_FOUND", "Danh mục không hỗ trợ Excel.")
    };

    private sealed record CatalogCreateClass(RequestCreateLopDto Body) : QuanLyThieuNhi.Models.Interfaces.IApiRequest<Guid>
    {
        public MediatR.IRequest<Guid> ToRequest() => new CreateLopCommand(Body.PhanNganh, Body.TenLop, Body.NamHocId);
    }
}
