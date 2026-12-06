using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class NamHocController
{
    [HttpGet("attendance")]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    public Task<IReadOnlyList<AndroidYear>> AttendanceYears(CancellationToken ct) =>
        Handler(new ListAttendanceYearsRequest(), ct);
}
