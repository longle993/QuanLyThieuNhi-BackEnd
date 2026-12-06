using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

public partial class GiaoLyVienController
{
    [HttpGet("attendance")]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    public Task<IReadOnlyList<OpsCatalogPerson>> AttendanceCatechists([Bind(Prefix = "")] ListAttendanceCatechistsRequest request, CancellationToken ct) =>
        Handler(request, ct);
}
