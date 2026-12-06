using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Controllers;

public abstract partial class BaseController
{
    protected async Task<CatalogDeletePreview> PreviewCatalogDelete(IRawApiRequest<CatalogDeletePreview> request,
        string function, CancellationToken ct)
    {
        await RequireCatalogDeletePermissions(function);
        return await Handler(request, ct);
    }

    protected async Task<IActionResult> DeleteCatalogRecords(IApiRequest request, string function, CancellationToken ct)
    {
        await RequireCatalogDeletePermissions(function);
        return await Handler(request, ct);
    }

    private async Task RequireCatalogDeletePermissions(string function)
    {
        await RequirePermission(function, ActionIds.View);
        await RequirePermission(function, ActionIds.Delete);
    }

    private async Task RequirePermission(string function, string action)
    {
        var policy = PermissionAttribute.GetPolicyName(function, action, allowActiveAdmin: false);
        var authorization = HttpContext.RequestServices.GetRequiredService<IAuthorizationService>();
        if (!(await authorization.AuthorizeAsync(User, HttpContext, policy)).Succeeded)
            throw AndroidFailure.Forbidden();
    }
}
