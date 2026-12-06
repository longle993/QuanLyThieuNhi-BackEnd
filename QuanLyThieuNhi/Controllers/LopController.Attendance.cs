using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

public partial class LopController
{
    [HttpGet("attendance")]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    public Task<IReadOnlyList<OpsCatalogClass>> AttendanceClasses([Bind(Prefix = "")] ListAttendanceClassesRequest request, CancellationToken ct) =>
        Handler(request, ct);
}
