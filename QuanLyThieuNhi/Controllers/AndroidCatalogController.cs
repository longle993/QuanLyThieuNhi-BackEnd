using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;

namespace QuanLyThieuNhi.Controllers;

[Route("api/v1/catalog")]
[Authorize(AuthenticationSchemes = AndroidBearer.Scheme)]
[Permission(FunctionIds.BuoiDiemDanh, ActionIds.View)]
public sealed class AndroidCatalogController : BaseController
{
    [HttpGet("years")]
    public Task<AndroidItems<AndroidYear>> Years(CancellationToken ct) =>
        SendAsync(new AndroidYears(Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!)), ct);
}
