using QuanLyThieuNhi.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using Microsoft.AspNetCore.Authorization;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Models.Requests;
using QuanLyThieuNhi.Models;

namespace QuanLyThieuNhi.Controllers
{
    [Authorize]
    public partial class GiaoLyVienController : BaseController
    {
        [HttpGet]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.View, allowActiveAdmin: true)]
        [ProducesResponseType<ApiResult<IReadOnlyList<GiaoLyVienListItemDto>>>(StatusCodes.Status200OK)]
        public Task<ActionResult<ApiResult<IReadOnlyList<GiaoLyVienListItemDto>>>> GetList(CancellationToken ct)
            => Handler(new RequestGetGiaoLyVienList(), ct);

        [HttpGet("{id:guid}")]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.View, allowActiveAdmin: true)]
        [ProducesResponseType<ApiResult<GiaoLyVienDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResult<GiaoLyVienDto?>>> GetById([FromRoute] Guid id, CancellationToken ct)
        {
            var request = new RequestGetGiaoLyVienById { Id = id };
            var profile = await SendAsync(request.ToRequest(), ct);
            if (profile is null)
                return NotFound(ErrorResult(ApiResultErrorCodes.NotFound, "Không tìm thấy giáo lý viên."));

            return Ok(ApiResult<GiaoLyVienDto?>.Success(profile));
        }


        [HttpPost]
        [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status201Created)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ApiResult<object>>> Create([FromBody] RequestCreateGiaoLyVien request, CancellationToken ct)
            => await Handler(request, ct, nameof(GetById));


        [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
        [HttpPut("{giaoLyVienId:guid}/user")]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ApiResult<object>>> AssignUser(RequestAssignGiaoLyVienUser request, CancellationToken ct)
            => await Handler(request, ct, result => MapAssignmentResult(result, request));

        private ActionResult<ApiResult<object>> MapAssignmentResult(
            AssignGiaoLyVienResult result, RequestAssignGiaoLyVienUser request)
        {
            return result switch
            {
                AssignGiaoLyVienResult.Assigned =>
                    Ok(ApiResult<object>.Success(new { giaoLyVienId = request.GiaoLyVienId, userId = request.Body.UserId })),
                AssignGiaoLyVienResult.AccountNotFound =>
                    NotFound(ErrorResult(ApiResultErrorCodes.NotFound, "Không tìm thấy tài khoản.")),
                AssignGiaoLyVienResult.GiaoLyVienNotFound =>
                    NotFound(ErrorResult(ApiResultErrorCodes.NotFound, "Không tìm thấy giáo lý viên.")),
                AssignGiaoLyVienResult.AccountAlreadyLinked =>
                    Conflict(ErrorResult(ApiResultErrorCodes.Conflict, "Tài khoản đã gắn với giáo lý viên khác.")),
                AssignGiaoLyVienResult.GiaoLyVienAlreadyLinked =>
                    Conflict(ErrorResult(ApiResultErrorCodes.Conflict, "Giáo lý viên đã có tài khoản.")),
                AssignGiaoLyVienResult.ConcurrentUpdate =>
                    Conflict(ErrorResult(ApiResultErrorCodes.Conflict, "Tài khoản vừa được cập nhật. Hãy thử lại.")),
                _ => throw new InvalidOperationException("Kết quả gán tài khoản không hợp lệ.")
            };
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.Update, allowActiveAdmin: true)]
        public Task<IActionResult> Update([FromRoute] Guid id, [FromBody] UpdateGiaoLyVienBody body, CancellationToken ct)
            => Handler(new RequestUpdateGiaoLyVien(id, body), ct);

        [HttpPost("{id:guid}/qr")]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.Update, allowActiveAdmin: true)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public Task<IActionResult> IssueQr([FromRoute] Guid id, CancellationToken ct)
            => Handler(new RequestIssuePersonQrCode(QrPersonKind.GiaoLyVien, id), ct);

        [HttpGet("{id:guid}/qr")]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.View, allowActiveAdmin: true)]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "image/png")]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetQr([FromRoute] Guid id, CancellationToken ct)
        {
            var request = new RequestGetPersonQrCode(QrPersonKind.GiaoLyVien, id);
            var code = await SendAsync(request.ToRequest(), ct);
            return File(QrPng.Render(code), "image/png");
        }

        [HttpPost("{id:guid}/qr/rotate")]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.Update, allowActiveAdmin: true)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public Task<IActionResult> RotateQr([FromRoute] Guid id, CancellationToken ct)
            => Handler(new RequestRotatePersonQrCode(QrPersonKind.GiaoLyVien, id), ct);

        [HttpDelete("{id:guid}")]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.Delete, allowActiveAdmin: true)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public Task<IActionResult> Delete([FromRoute] Guid id, CancellationToken ct)
            => Handler(new RequestDeleteGiaoLyVien(id), ct);

        private static ApiResult<object> ErrorResult(ApiResultErrorCodes code, string message)
        {
            return ApiResult<object>.Failure([new ApiResultError(code, message)]);
        }
    }

}
