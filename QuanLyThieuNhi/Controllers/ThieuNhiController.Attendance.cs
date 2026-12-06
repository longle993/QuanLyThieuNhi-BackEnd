using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class ThieuNhiController
{
    [HttpGet("attendance")]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    public Task<IReadOnlyList<OpsCatalogPerson>> AttendanceStudents([Bind(Prefix = "")] ListAttendanceStudentsRequest request, CancellationToken ct) =>
        Handler(request, ct);
}
