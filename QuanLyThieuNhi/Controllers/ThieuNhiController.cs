using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests;
using QuanLyThieuNhi.Models;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class ThieuNhiController : BaseController
{
    [HttpGet]
    [Permission(FunctionIds.ThieuNhi, ActionIds.View, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<IReadOnlyList<ThieuNhiDto>>>(StatusCodes.Status200OK)]
    public Task<ActionResult<ApiResult<IReadOnlyList<ThieuNhiDto>>>> GetList(CancellationToken ct)
        => Handler(new RequestGetThieuNhiList(), ct);

    [HttpGet("{id:guid}")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.View, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<ThieuNhiDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<ApiResult<ThieuNhiDto>>> GetById([FromRoute] Guid id, CancellationToken ct)
        => Handler(new RequestGetThieuNhiById(id), ct);

    [HttpPost]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Create, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<object>>> Create([FromBody] ThieuNhiBody body, CancellationToken ct)
        => Handler(new RequestCreateThieuNhi(body), ct, nameof(GetById));

    [HttpPut("{id:guid}")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Update, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Update([FromRoute] Guid id, [FromBody] ThieuNhiBody body, CancellationToken ct)
        => Handler(new RequestUpdateThieuNhi(id, body), ct);

    [HttpPost("{id:guid}/qr")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Update, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> IssueQr([FromRoute] Guid id, CancellationToken ct)
        => Handler(new RequestIssuePersonQrCode(QrPersonKind.ThieuNhi, id), ct);

    [HttpGet("{id:guid}/qr")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.View, allowActiveAdmin: true)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "image/png")]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetQr([FromRoute] Guid id, CancellationToken ct)
    {
        var request = new RequestGetPersonQrCode(QrPersonKind.ThieuNhi, id);
        var code = await SendAsync(request.ToRequest(), ct);
        return File(QrPng.Render(code), "image/png");
    }

    [HttpPost("{id:guid}/qr/rotate")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Update, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> RotateQr([FromRoute] Guid id, CancellationToken ct)
        => Handler(new RequestRotatePersonQrCode(QrPersonKind.ThieuNhi, id), ct);

    [HttpDelete("{id:guid}")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Delete, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Delete([FromRoute] Guid id, CancellationToken ct)
        => Handler(new RequestDeleteThieuNhi(id), ct);
}
