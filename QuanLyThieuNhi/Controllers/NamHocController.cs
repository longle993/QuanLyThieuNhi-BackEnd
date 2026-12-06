using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class NamHocController : BaseController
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
    public Task<ActionResult<ApiResult<NamHocDto>>> GetById([Bind(Prefix = "")] RequestGetNamHocById request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpPost]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [Permission(FunctionIds.NamHoc, ActionIds.Create, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    public Task<ActionResult<ApiResult<object>>> Create([FromBody] RequestCreateNamHoc request, CancellationToken ct)
        => Handler(request, ct, nameof(GetById));

    [HttpPut("{id:guid}")]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [Permission(FunctionIds.NamHoc, ActionIds.Update, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Update(UpdateNamHocRequest request, CancellationToken ct)
        => Handler(request, ct);

    [HttpDelete("{id:guid}")]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [Permission(FunctionIds.NamHoc, ActionIds.Delete, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Delete([Bind(Prefix = "")] RequestDeleteNamHoc request, CancellationToken ct) =>
        Handler(request, ct);
}
