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
using Microsoft.AspNetCore.Http;
using QuanLyThieuNhi.Application.Models;

namespace QuanLyThieuNhi.Controllers;

public class AuthController(IAntiforgery antiforgery, UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn, IPermissionService permissions, AppDbContext db) : BaseController
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<ApiResult<object>>> Login([FromBody] LoginRequest request)
    {
        var result = await signIn.PasswordSignInAsync(request.UserName, request.Password, isPersistent: false, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            return Unauthorized(ApiResult<object>.Failure(
                [new ApiResultError(ApiResultErrorCodes.Unauthorize,
                "Tài khoản hoặc mật khẩu không đúng")]));
        }

        return Ok(ApiResult<object>.Success(new { userName = request.UserName }));
    }

    private const string WebAuthRoute = "~/api/checkin-ops/auth/";

    [AllowAnonymous]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpGet("csrf")]
    [HttpGet(WebAuthRoute + "csrf")]
    public IActionResult Csrf() => Ok(new { requestToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [AllowAnonymous]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPost("login/email")]
    [HttpPost(WebAuthRoute + "login")]
    public async Task<OpsUser> LoginCheckInWeb([FromBody] LoginCheckInWebRequest request, CancellationToken ct)
    {
        var normalized = users.NormalizeEmail(request.Email.Trim());
        var matches = await users.Users.Where(x => x.NormalizedEmail == normalized).Take(2).ToListAsync(ct);
        if (matches.Count != 1 || !matches[0].EmailConfirmed ||
            !(await signIn.CheckPasswordSignInAsync(matches[0], request.Password, lockoutOnFailure: true)).Succeeded ||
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
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpGet("me")]
    [HttpGet(WebAuthRoute + "me")]
    public async Task<OpsUser> Me(CancellationToken ct) =>
        await ProfileAsync(await users.GetUserAsync(User) ?? throw AndroidFailure.Unauthorized(), ct);

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPost("logout")]
    [HttpPost(WebAuthRoute + "logout")]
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

    public sealed record LoginCheckInWebRequest([Required, EmailAddress, MaxLength(254)] string Email,
        [Required, MaxLength(1024)] string Password);
    public sealed record OpsUser(Guid Id, string Email, string FullName, IReadOnlyCollection<string> Permissions);

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPost("change-password")]
    [HttpPost(WebAuthRoute + "change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        if (request.NewPassword != request.ConfirmPassword)
            throw AndroidFailure.Validation("Xác nhận mật khẩu mới không khớp.");
        if (request.NewPassword == request.CurrentPassword)
            throw AndroidFailure.Validation("Mật khẩu mới phải khác mật khẩu hiện tại.");

        var user = await users.GetUserAsync(User) ?? throw AndroidFailure.Unauthorized();
        AccountController.Ensure(await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword));
        await signIn.RefreshSignInAsync(user);
        return Ok(new { changed = true });
    }

    public sealed record ChangePasswordRequest([Required, MaxLength(1024)] string CurrentPassword,
        [Required, MaxLength(1024)] string NewPassword, [Required, MaxLength(1024)] string ConfirmPassword);
}

public sealed record LoginRequest(string UserName, string Password);
