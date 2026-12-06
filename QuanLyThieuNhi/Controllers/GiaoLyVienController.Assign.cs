using QuanLyThieuNhi.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

public partial class GiaoLyVienController
{
    [HttpGet("~/api/checkin-ops/assignments")]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Permission(FunctionIds.PhanCongGiaoLyVien, ActionIds.View)]
    public Task<AndroidItems<AndroidAssignment>> Assignments([Bind(Prefix = "")] LoadOpsAssignmentsRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpPost("~/api/checkin-ops/assignments")]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Permission(FunctionIds.PhanCongGiaoLyVien, ActionIds.Create)]
    public Task<AndroidAssignment> CreateAssignment(CreateGiaoLyVienAssignmentRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpPut("~/api/checkin-ops/assignments/{id:guid}")]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Permission(FunctionIds.PhanCongGiaoLyVien, ActionIds.Update)]
    public Task<AndroidAssignment> UpdateAssignment(UpdateGiaoLyVienAssignmentRequest request, CancellationToken ct)
        => Handler(request, ct);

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
}
