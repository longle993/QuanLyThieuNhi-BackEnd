using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Queries.CheckInOps;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

[Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
[ServiceFilter(typeof(CheckInOpsAccess))]
[ServiceFilter(typeof(CheckInOpsAntiforgery))]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class DashboardController : BaseController
{
    [HttpGet("layout")]
    [HttpGet("~/api/checkin-ops/dashboard-layout")]
    [HttpGet("~/api/DiemDanh/dashboard-layout")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<DashboardLayout> ReadLayout(CancellationToken ct) =>
        Handler(new ReadDashboardLayoutRequest(), ct);

    [HttpPut("layout")]
    [HttpPut("~/api/checkin-ops/dashboard-layout")]
    [HttpPut("~/api/DiemDanh/dashboard-layout")]
    public Task<DashboardLayout> SaveLayout(SaveDashboardLayoutRequest request, CancellationToken ct)
        => Handler(request, ct);
}
