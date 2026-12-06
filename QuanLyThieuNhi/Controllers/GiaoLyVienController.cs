using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Models.Requests.Android;
using QuanLyThieuNhi.Models.Requests;
using QuanLyThieuNhi.Models;

namespace QuanLyThieuNhi.Controllers
{
    [Authorize]
    public partial class GiaoLyVienController : BaseController
    {
        [HttpGet]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.View, allowActiveAdmin: true)]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [ProducesResponseType<ApiResult<IReadOnlyList<GiaoLyVienListItemDto>>>(StatusCodes.Status200OK)]
        public Task<ActionResult<ApiResult<IReadOnlyList<GiaoLyVienListItemDto>>>> GetList(CancellationToken ct) =>
            Handler(new RequestGetGiaoLyVienList(), ct);

        private const string LegacyRoute = "~/api/checkin-ops/catalog-admin/catechists";

        [HttpGet("{id:guid}")]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.View, allowActiveAdmin: true)]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [ProducesResponseType<ApiResult<GiaoLyVienDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResult<GiaoLyVienDto?>>> GetById([Bind(Prefix = "")] RequestGetGiaoLyVienById request, CancellationToken ct)
        {
            var profile = await Handler(request, ct);
            if (profile is null)
                return NotFound(ErrorResult(ApiResultErrorCodes.NotFound, "Không tìm thấy giáo lý viên."));

            return Ok(ApiResult<GiaoLyVienDto?>.Success(profile));
        }

        [HttpPost]
        [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
        [ServiceFilter(typeof(CheckInOpsAntiforgery))]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status201Created)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public Task<ActionResult<ApiResult<object>>> Create([FromBody] RequestCreateGiaoLyVien request, CancellationToken ct)
            => Handler(request, ct, nameof(GetById));

        [HttpPut("{id:guid}")]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.Update, allowActiveAdmin: true)]
        [ServiceFilter(typeof(CheckInOpsAntiforgery))]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public Task<IActionResult> Update(UpdateGiaoLyVienRequest request, CancellationToken ct)
            => Handler(request, ct);

        [HttpPost("{id:guid}/qr")]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.Update, allowActiveAdmin: true)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public Task<IActionResult> IssueQr([Bind(Prefix = "")] PersonQrRequest request, CancellationToken ct) =>
            NoContentAfter(request.ToIssueRequest(QrPersonKind.GiaoLyVien), ct);

        [HttpGet("{id:guid}/qr")]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.View, allowActiveAdmin: true)]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "image/png")]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetQr([Bind(Prefix = "")] PersonQrRequest request, CancellationToken ct)
        {
            var code = await Handler(request.ToReadRequest(QrPersonKind.GiaoLyVien), ct);
            return File(QrPng.Render(code), "image/png");
        }

        [HttpPost("{id:guid}/qr/rotate")]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.Update, allowActiveAdmin: true)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public Task<IActionResult> RotateQr([Bind(Prefix = "")] PersonQrRequest request, CancellationToken ct) =>
            NoContentAfter(request.ToRotateRequest(QrPersonKind.GiaoLyVien), ct);

        [HttpDelete("{id:guid}")]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.Delete, allowActiveAdmin: true)]
        [ServiceFilter(typeof(CheckInOpsAntiforgery))]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.Delete, allowActiveAdmin: true)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public Task<IActionResult> Delete([Bind(Prefix = "")] RequestDeleteGiaoLyVien request, CancellationToken ct) =>
            Handler(request, ct);

        private static ApiResult<object> ErrorResult(ApiResultErrorCodes code, string message)
        {
            return ApiResult<object>.Failure([new ApiResultError(code, message)]);
        }

        [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
        [ServiceFilter(typeof(CheckInOpsAccess))]
        [ServiceFilter(typeof(CheckInOpsAntiforgery))]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [HttpPost(LegacyRoute + "/bulk/preview")]
        [HttpPost("bulk/preview")]
        [HttpPost("catalog/bulk/preview")]
        public Task<CatalogDeletePreview> PreviewDelete(PreviewGiaoLyVienDeleteRequest request, CancellationToken ct) =>
            PreviewCatalogDelete(request, FunctionIds.GiaoLyVien, ct);

        [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
        [ServiceFilter(typeof(CheckInOpsAccess))]
        [ServiceFilter(typeof(CheckInOpsAntiforgery))]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [HttpPost(LegacyRoute + "/bulk/delete")]
        [HttpPost("bulk/delete")]
        [HttpPost("catalog/bulk/delete")]
        public Task<IActionResult> DeleteBulk(DeleteGiaoLyVienBulkRequest request, CancellationToken ct) =>
            DeleteCatalogRecords(request, FunctionIds.GiaoLyVien, ct);

        [HttpPost("sessions/{id:guid}/check-ins")]
        [HttpPost("~/api/checkin-ops/sessions/{id:guid}/catechists/check-ins")]
        [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
        [ServiceFilter(typeof(CheckInOpsAccess))]
        [ServiceFilter(typeof(CheckInOpsAntiforgery))]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [Permission(FunctionIds.BuoiDiemDanh, ActionIds.CheckIn)]
        [Permission(FunctionIds.BuoiDiemDanh, ActionIds.CheckInCatechist)]
        public Task<AndroidCheckInResult> CheckInCatechist([Bind(Prefix = "")] AndroidCatechistCheckInRequest request, CancellationToken ct) =>
            Handler(request, ct);
    }

}
