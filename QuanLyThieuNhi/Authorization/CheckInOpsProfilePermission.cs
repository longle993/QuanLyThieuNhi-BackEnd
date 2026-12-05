using Microsoft.AspNetCore.Authorization;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Authorization;

internal static class CheckInOpsProfilePermission
{
    internal static async Task<QrPersonKind> AuthorizeAsync(IAuthorizationService authorization, HttpContext context,
        string personType, string action, bool allowActiveAdmin)
    {
        var (kind, function) = personType.ToUpperInvariant() switch
        {
            "STUDENT" => (QrPersonKind.ThieuNhi, FunctionIds.ThieuNhi),
            "CATECHIST" => (QrPersonKind.GiaoLyVien, FunctionIds.GiaoLyVien),
            _ => throw new AndroidFailure(400, "PERSON_TYPE_INVALID", "Loại hồ sơ không hợp lệ.")
        };
        var policy = PermissionAttribute.GetPolicyName(function, action, allowActiveAdmin);
        if (!(await authorization.AuthorizeAsync(context.User, context, policy)).Succeeded)
            throw AndroidFailure.Forbidden();
        return kind;
    }
}
