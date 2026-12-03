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
    public Task<AndroidTokens> Login(AndroidLoginBody body, CancellationToken ct) =>
        SendAsync(body.ToRequest(), ct);

    [AllowAnonymous]
    [HttpPost("refresh")]
    public Task<AndroidTokens> Refresh(AndroidRefreshBody body, CancellationToken ct) =>
        SendAsync(body.ToRequest(), ct);

    [HttpPost("logout")]
    [Authorize(AuthenticationSchemes = AndroidBearer.Scheme)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await SendAsync(new AndroidLogout(Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
            Guid.Parse(User.FindFirstValue(AndroidBearer.SessionClaim)!)), ct);
        return NoContent();
    }

    [HttpPut("/api/v1/admin/android-accounts/{id:guid}/activation")]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    public async Task<IActionResult> SetActivation(Guid id, AndroidActivationBody body, CancellationToken ct)
    {
        await SendAsync(new AndroidActivation(id, body.Enabled!.Value), ct);
        return NoContent();
    }
}
