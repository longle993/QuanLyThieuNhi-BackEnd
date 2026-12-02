using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

public sealed class LichDiemDanhController : BaseController
{
    [HttpGet]
    [Permission(FunctionIds.LichDiemDanh, ActionIds.View, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<IReadOnlyList<LichDiemDanhDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    public Task<ActionResult<ApiResult<IReadOnlyList<LichDiemDanhDto>>>> GetList(
        RequestGetLichDiemDanhList request) => Handler(request);

    [HttpGet("{id:guid}")]
    [Permission(FunctionIds.LichDiemDanh, ActionIds.View, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<LichDiemDanhDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<ApiResult<LichDiemDanhDto>>> GetById(RequestGetLichDiemDanhById request) => Handler(request);

    [HttpPost]
    [Permission(FunctionIds.LichDiemDanh, ActionIds.Create, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<object>>> Create(RequestCreateLichDiemDanh request)
        => Handler(request, nameof(GetById));

    [HttpPost("bulk")]
    [Permission(FunctionIds.LichDiemDanh, ActionIds.Create, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<IReadOnlyList<Guid>>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<IReadOnlyList<Guid>>>> CreateBulk(RequestCreateLichDiemDanhBulk request)
        => Handler(request, ids => CreatedAtAction(nameof(GetList), new
        {
            ngayTu = request.Body.NgayTu.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ngayDen = request.Body.NgayDen.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        }, ApiResult<IReadOnlyList<Guid>>.Success(ids)));

    [HttpPut("{id:guid}")]
    [Permission(FunctionIds.LichDiemDanh, ActionIds.Update, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Update(RequestUpdateLichDiemDanh request) => Handler(request);

    [HttpDelete("{id:guid}")]
    [Permission(FunctionIds.LichDiemDanh, ActionIds.Delete, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Delete(RequestDeleteLichDiemDanh request) => Handler(request);
}
