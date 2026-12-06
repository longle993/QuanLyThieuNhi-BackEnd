using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Models.Requests.Android;

namespace QuanLyThieuNhi.Controllers;

[Route("api/v1/auth")]
public sealed class AndroidAuthController : BaseController
{
    [AllowAnonymous]
    [HttpPost("login")]
    public Task<AndroidTokens> Login([FromBody] AndroidLoginRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [AllowAnonymous]
    [HttpPost("refresh")]
    public Task<AndroidTokens> Refresh([FromBody] AndroidRefreshRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpPost("logout")]
    [Authorize(AuthenticationSchemes = AndroidBearer.Scheme)]
    public Task<IActionResult> Logout(CancellationToken ct) =>
        Handler(new LogoutAndroidRequest(Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
        Guid.Parse(User.FindFirstValue(AndroidBearer.SessionClaim)!)), ct);

    [HttpPut("/api/v1/admin/android-accounts/{id:guid}/activation")]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    public Task<IActionResult> SetActivation(UpdateAndroidActivationRequest request, CancellationToken ct)
        => Handler(request, ct);
}
