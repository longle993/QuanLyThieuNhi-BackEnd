using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Persistence.Identity;

namespace QuanLyThieuNhi.Infrastructure.Authorization;

public sealed class PermissionAuthorizationHandler(
    IPermissionService permissions,
    UserManager<ApplicationUser> users)
    : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(users.GetUserId(context.User), out var userId))
        {
            return;
        }

        var ct = (context.Resource as HttpContext)?.RequestAborted ?? CancellationToken.None;
        if (await permissions.HasPermissionAsync(userId, requirement.FunctionId, requirement.ActionId, ct))
        {
            context.Succeed(requirement);
        }
    }
}
