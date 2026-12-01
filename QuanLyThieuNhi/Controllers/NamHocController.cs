using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

public sealed class NamHocController : BaseController
{
    [HttpGet]
    [Permission(FunctionIds.NamHoc, ActionIds.View, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<IReadOnlyList<NamHocDto>>>(StatusCodes.Status200OK)]
    public Task<ActionResult<ApiResult<IReadOnlyList<NamHocDto>>>> GetList(CancellationToken ct)
        => Handler(new RequestGetNamHocList(), ct);

    [HttpGet("{id:guid}")]
    [Permission(FunctionIds.NamHoc, ActionIds.View, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<NamHocDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<ApiResult<NamHocDto>>> GetById([FromRoute] Guid id, CancellationToken ct)
        => Handler(new RequestGetNamHocById(id), ct);

    [HttpPost]
    [Permission(FunctionIds.NamHoc, ActionIds.Create, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    public Task<ActionResult<ApiResult<object>>> Create([FromBody] RequestCreateNamHoc request, CancellationToken ct)
        => Handler(request, ct, nameof(GetById));

    [HttpPut("{id:guid}")]
    [Permission(FunctionIds.NamHoc, ActionIds.Update, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Update([FromRoute] Guid id, [FromBody] UpdateNamHocBody body, CancellationToken ct)
        => Handler(new RequestUpdateNamHoc(id, body), ct);

    [HttpDelete("{id:guid}")]
    [Permission(FunctionIds.NamHoc, ActionIds.Delete, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Delete([FromRoute] Guid id, CancellationToken ct)
        => Handler(new RequestDeleteNamHoc(id), ct);
}
