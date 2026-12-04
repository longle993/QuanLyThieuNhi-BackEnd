using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Persistence.Identity;
using QuanLyThieuNhi.Persistence;

namespace QuanLyThieuNhi.Controllers;

[Route("api/checkin-ops/auth")]
[ServiceFilter(typeof(CheckInOpsAntiforgery))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CheckInOpsAuthController(IAntiforgery antiforgery, UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn, IPermissionService permissions, AppDbContext db) : BaseController
{
    [AllowAnonymous]
    [HttpGet("csrf")]
    public IActionResult Csrf() => Ok(new { requestToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<OpsUser> Login(LoginBody body, CancellationToken ct)
    {
        var normalized = users.NormalizeEmail(body.Email.Trim());
        var matches = await users.Users.Where(x => x.NormalizedEmail == normalized).Take(2).ToListAsync(ct);
        if (matches.Count != 1 || !matches[0].EmailConfirmed ||
            !(await signIn.CheckPasswordSignInAsync(matches[0], body.Password, lockoutOnFailure: true)).Succeeded ||
            await users.GetTwoFactorEnabledAsync(matches[0]))
            throw AndroidFailure.Unauthorized();

        var user = matches[0];
        var profile = await ProfileAsync(user, ct);
        if (!profile.Permissions.Contains($"{FunctionIds.BuoiDiemDanh}:{ActionIds.ManageView}"))
            throw AndroidFailure.Forbidden();
        await signIn.SignInAsync(user, isPersistent: false);
        return profile;
    }

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [HttpGet("me")]
    public async Task<OpsUser> Me(CancellationToken ct) =>
        await ProfileAsync(await users.GetUserAsync(User) ?? throw AndroidFailure.Unauthorized(), ct);

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return Ok(new { });
    }

    private async Task<OpsUser> ProfileAsync(ApplicationUser user, CancellationToken ct)
    {
        var linkedName = user.GiaoLyVienId is { } id
            ? await db.GiaoLyViens.AsNoTracking().Where(x => x.Id == id)
                .Select(x => x.HoTenDem + " " + x.Ten).SingleOrDefaultAsync(ct)
            : null;
        return new(user.Id, user.Email ?? "", linkedName?.Trim() ?? user.UserName ?? user.Email ?? "",
            await permissions.GetPermissionAsync(user.Id, ct));
    }

    public sealed record LoginBody([Required, EmailAddress, MaxLength(254)] string Email,
        [Required, MaxLength(1024)] string Password);
    public sealed record OpsUser(Guid Id, string Email, string FullName, IReadOnlyCollection<string> Permissions);
}
