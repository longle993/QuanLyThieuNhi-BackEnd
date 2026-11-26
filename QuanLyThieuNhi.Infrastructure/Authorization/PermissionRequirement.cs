using Microsoft.AspNetCore.Authorization;

namespace QuanLyThieuNhi.Infrastructure.Authorization;

public sealed record PermissionRequirement(string FunctionId, string ActionId, bool AllowActiveAdmin = false)
    : IAuthorizationRequirement;
