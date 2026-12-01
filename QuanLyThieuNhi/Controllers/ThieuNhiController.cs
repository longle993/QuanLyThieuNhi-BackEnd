using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

public sealed class ThieuNhiController : BaseController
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

    [HttpDelete("{id:guid}")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Delete, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Delete([FromRoute] Guid id, CancellationToken ct)
        => Handler(new RequestDeleteThieuNhi(id), ct);
}
