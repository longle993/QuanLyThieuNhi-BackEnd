using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.Qr;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Enums;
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
        var owner = await SendAsync(request.ToRequest(), ct);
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

        var result = await SendAsync(new GetQrScanDetailsQuery(owner, request.NamHocId), ct);
        return Ok(ApiResult<QrScanDto>.Success(result));
    }
}
