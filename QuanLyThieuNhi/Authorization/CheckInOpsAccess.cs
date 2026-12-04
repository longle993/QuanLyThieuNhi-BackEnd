using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Persistence.Identity;

namespace QuanLyThieuNhi.Authorization;

public sealed class CheckInOpsAccess(UserManager<ApplicationUser> users, IPermissionService permissions)
    : IAsyncAuthorizationFilter
{
    public const string CookiePolicy = "CheckInOps.Cookie";

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var user = await users.GetUserAsync(context.HttpContext.User);
        if (user is null || !user.EmailConfirmed || await users.IsLockedOutAsync(user))
        {
            context.Result = new UnauthorizedResult();
            return;
        }
        if (!await permissions.HasPermissionAsync(user.Id, FunctionIds.BuoiDiemDanh, ActionIds.ManageView,
            context.HttpContext.RequestAborted))
            context.Result = new ForbidResult(IdentityConstants.ApplicationScheme);
    }
}
