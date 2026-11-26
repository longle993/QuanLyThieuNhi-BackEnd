using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace QuanLyThieuNhi.Infrastructure.Authorization;

public sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
    : DefaultAuthorizationPolicyProvider(options)
{
    public const string Prefix = "PERMISSION:";
    public const string OrActiveAdminPrefix = "PERMISSION_OR_ACTIVE_ADMIN:";

    public override Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        var allowActiveAdmin = policyName.StartsWith(OrActiveAdminPrefix, StringComparison.OrdinalIgnoreCase);
        if (!allowActiveAdmin && !policyName.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            return base.GetPolicyAsync(policyName);
        }

        var prefix = allowActiveAdmin ? OrActiveAdminPrefix : Prefix;
        var parts = policyName[prefix.Length..].Split(':');
        if (parts.Length != 2 || parts.Any(part => string.IsNullOrWhiteSpace(part) || part != part.Trim()))
        {
            throw new InvalidOperationException(
                $"Policy '{policyName}' phải có dạng {prefix}<functionId>:<actionId>.");
        }

        var policy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(parts[0], parts[1], allowActiveAdmin))
            .Build();

        return Task.FromResult<AuthorizationPolicy?>(policy);
    }
}
