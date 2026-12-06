using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.CheckInOps;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

public sealed class LichDiemDanhController : BaseController
{
    [HttpGet("weekly")]
    [HttpGet("~/api/checkin-ops/schedules")]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<AndroidItems<WeeklySlotDto>> Schedules([Bind(Prefix = "")] ListWeeklySlotsRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpPost("weekly")]
    [HttpPost("~/api/checkin-ops/schedules")]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Create)]
    public Task<WeeklySlotDto> CreateSchedule(CreateWeeklySlotRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpPut("weekly/{id:guid}")]
    [HttpPut("~/api/checkin-ops/schedules/{id:guid}")]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Update)]
    public Task<WeeklySlotDto> UpdateSchedule(UpdateWeeklySlotRequest request, CancellationToken ct)
        => Handler(request, ct);

    [HttpPut("weekly/{id:guid}/exceptions/{date}")]
    [HttpPut("~/api/checkin-ops/schedules/{id:guid}/exceptions/{date}")]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Update)]
    public Task<WeeklyExceptionDto> SaveException(SaveWeeklyExceptionRequest request, CancellationToken ct)
        => Handler(request, ct);

    [HttpGet]
    [Permission(FunctionIds.LichDiemDanh, ActionIds.View, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<IReadOnlyList<LichDiemDanhDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    public Task<ActionResult<ApiResult<IReadOnlyList<LichDiemDanhDto>>>> GetList(
        RequestGetLichDiemDanhList request, CancellationToken ct) => Handler(request, ct);

    [HttpGet("{id:guid}")]
    [Permission(FunctionIds.LichDiemDanh, ActionIds.View, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<LichDiemDanhDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<ApiResult<LichDiemDanhDto>>> GetById(RequestGetLichDiemDanhById request, CancellationToken ct) => Handler(request, ct);

    [HttpPost]
    [Permission(FunctionIds.LichDiemDanh, ActionIds.Create, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<object>>> Create(RequestCreateLichDiemDanh request, CancellationToken ct)
        => Handler(request, ct, nameof(GetById));

    [HttpPost("bulk")]
    [Permission(FunctionIds.LichDiemDanh, ActionIds.Create, allowActiveAdmin: true)]
    [ProducesResponseType<ApiResult<IReadOnlyList<Guid>>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<IReadOnlyList<Guid>>>> CreateBulk(RequestCreateLichDiemDanhBulk request, CancellationToken ct)
        => Handler(request, ct, (IReadOnlyList<Guid> ids) =>
            (ActionResult<ApiResult<IReadOnlyList<Guid>>>)CreatedAtAction(nameof(GetList), new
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
    public Task<IActionResult> Update(RequestUpdateLichDiemDanh request, CancellationToken ct)
        => Handler(request, ct);

    [HttpDelete("{id:guid}")]
    [Permission(FunctionIds.LichDiemDanh, ActionIds.Delete, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Delete(RequestDeleteLichDiemDanh request, CancellationToken ct) => Handler(request, ct);
}
