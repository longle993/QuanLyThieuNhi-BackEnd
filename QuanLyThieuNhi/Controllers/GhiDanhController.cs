using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

public sealed class GhiDanhController : BaseController
{
    [HttpGet]
    [Permission(FunctionIds.GhiDanh, ActionIds.View, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<IReadOnlyList<GhiDanhDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    public Task<ActionResult<ApiResult<IReadOnlyList<GhiDanhDto>>>> GetList(
        [FromQuery] Guid? namHocId, [FromQuery] Guid? lopId, [FromQuery] Guid? thieuNhiId, CancellationToken ct)
        => Handler(new RequestGetGhiDanhList(namHocId, lopId, thieuNhiId), ct);

    [HttpGet("{id:guid}")]
    [Permission(FunctionIds.GhiDanh, ActionIds.View, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<GhiDanhDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<ApiResult<GhiDanhDto>>> GetById([FromRoute] Guid id, CancellationToken ct)
        => Handler(new RequestGetGhiDanhById(id), ct);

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
    public Task<IActionResult> Update([FromRoute] Guid id, [FromBody] UpdateGhiDanhBody body, CancellationToken ct)
        => Handler(new RequestUpdateGhiDanh(id, body), ct);

    [HttpDelete("{id:guid}")]
    [Permission(FunctionIds.GhiDanh, ActionIds.Delete, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Delete([FromRoute] Guid id, CancellationToken ct)
        => Handler(new RequestDeleteGhiDanh(id), ct);
}
