using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.GhiDanhCommand;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

public sealed class GhiDanhController : BaseController
{
    [HttpPost("transfers")]
    [HttpPost("~/api/checkin-ops/transfers")]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Permission(FunctionIds.GhiDanh, ActionIds.Transfer)]
    public Task<OpsTransferResult> Transfer(TransferOpsStudentRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpGet]
    [Permission(FunctionIds.GhiDanh, ActionIds.View, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<IReadOnlyList<GhiDanhDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    public Task<ActionResult<ApiResult<IReadOnlyList<GhiDanhDto>>>> GetList([Bind(Prefix = "")] RequestGetGhiDanhList request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpGet("{id:guid}")]
    [Permission(FunctionIds.GhiDanh, ActionIds.View, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<GhiDanhDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<ApiResult<GhiDanhDto>>> GetById([Bind(Prefix = "")] RequestGetGhiDanhById request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpPost]
    [Permission(FunctionIds.GhiDanh, ActionIds.Create, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<object>>> Create([FromBody] RequestCreateGhiDanh request, CancellationToken ct)
        => Handler(request, ct, nameof(GetById));

    [HttpPut("{id:guid}")]
    [Permission(FunctionIds.GhiDanh, ActionIds.Update, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Update(UpdateGhiDanhRequest request, CancellationToken ct)
        => Handler(request, ct);

    [HttpDelete("{id:guid}")]
    [Permission(FunctionIds.GhiDanh, ActionIds.Delete, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Delete([Bind(Prefix = "")] RequestDeleteGhiDanh request, CancellationToken ct) =>
        Handler(request, ct);
}
