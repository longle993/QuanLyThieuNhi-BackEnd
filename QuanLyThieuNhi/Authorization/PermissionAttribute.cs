using Microsoft.AspNetCore.Authorization;
using QuanLyThieuNhi.Infrastructure.Authorization;

namespace QuanLyThieuNhi.Authorization;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class PermissionAttribute : AuthorizeAttribute
{
    public PermissionAttribute(string functionId, string actionId, bool allowActiveAdmin = false)
    {
        var prefix = allowActiveAdmin
            ? PermissionPolicyProvider.OrActiveAdminPrefix
            : PermissionPolicyProvider.Prefix;

        Policy = $"{prefix}{functionId}:{actionId}";
    }
}
