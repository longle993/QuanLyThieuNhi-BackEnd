using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Models;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

[Authorize]
public sealed class QrController(IAuthorizationService authorization) : BaseController
{
    [HttpPost("resolve")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<ApiResult<QrScanDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResult<QrScanDto>>> Resolve(
        [FromBody] RequestResolvePersonQr request, CancellationToken ct)
    {
        var owner = await Handler(request, ct);
        var functionId = owner.Kind switch
        {
            QrPersonKind.GiaoLyVien => FunctionIds.GiaoLyVien,
            QrPersonKind.ThieuNhi => FunctionIds.ThieuNhi,
            _ => throw new InvalidOperationException("Loại hồ sơ QR không hợp lệ.")
        };

        var policy = PermissionAttribute.GetPolicyName(functionId, ActionIds.View, allowActiveAdmin: true);
        var authorized = await authorization.AuthorizeAsync(User, HttpContext, policy);
        if (!authorized.Succeeded)
        {
            return Forbid();
        }

        var result = await Handler(request.ToDetailsRequest(owner), ct);
        return Ok(ApiResult<QrScanDto>.Success(result));
    }

    [HttpGet("sessions/{id:guid}/cards/{personType}/{personId:guid}")]
    [HttpGet("~/api/checkin-ops/sessions/{id:guid}/cards/{personType}/{personId:guid}/qr")]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "image/png")]
    public async Task<IActionResult> PrintCard([Bind(Prefix = "")] RosterPersonRequest request, CancellationToken ct)
    {
        var kind = await CheckInRosterAccess.AuthorizePersonAsync(HttpContext, request.Id, request.PersonType, request.PersonId, ActionIds.View, authorization, ct);
        var code = await Handler(request.ToReadCardRequest(kind), ct);
        return File(QrPng.Render(code), "image/png");
    }

    [HttpPost("sessions/{id:guid}/cards/{personType}/{personId:guid}")]
    [HttpPost("~/api/checkin-ops/sessions/{id:guid}/cards/{personType}/{personId:guid}/qr")]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> IssuePrintedCard([Bind(Prefix = "")] RosterPersonRequest request, CancellationToken ct)
    {
        var kind = await CheckInRosterAccess.AuthorizePersonAsync(HttpContext, request.Id, request.PersonType, request.PersonId, ActionIds.Update, authorization, ct);
        return await NoContentAfter(request.ToIssueCardRequest(kind), ct);
    }
}
