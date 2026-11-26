using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Authorization;
using QuanLyThieuNhi.Infrastructure.Authorization;
using QuanLyThieuNhi.Persistence.Identity;

namespace QuanLyThieuNhi.Authorization;

internal static class GiaoLyVienAuthorization
{
    public const string AdminPolicy = "GiaoLyVien.Admin";

    public static IServiceCollection AddGiaoLyVienAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options => options.AddPolicy(AdminPolicy, policy => policy
            .RequireAuthenticatedUser()
            .AddRequirements(new ActiveAdminRequirement())));

        services.AddScoped<IAuthorizationHandler, ActiveAdminAuthorizationHandler>();
        return services;
    }
}

internal sealed class ActiveAdminRequirement : IAuthorizationRequirement;

internal sealed class ActiveAdminAuthorizationHandler(
    UserManager<ApplicationUser> users,
    RoleManager<Role> roles) : IAuthorizationHandler
{
    public async Task HandleAsync(AuthorizationHandlerContext context)
    {
        var requirements = context.PendingRequirements
            .Where(requirement => requirement is ActiveAdminRequirement or PermissionRequirement { AllowActiveAdmin: true })
            .ToArray();

        if (requirements.Length == 0 ||
            context.User.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(users.GetUserId(context.User), out _) ||
            !context.User.IsInRole(AppRoles.Admin) ||
            await roles.FindByNameAsync(AppRoles.Admin) is not { IsActive: true } ||
            await users.GetUserAsync(context.User) is not { } user ||
            !await users.IsInRoleAsync(user, AppRoles.Admin))
        {
            return;
        }

        foreach (var requirement in requirements)
        {
            context.Succeed(requirement);
        }
    }
}
