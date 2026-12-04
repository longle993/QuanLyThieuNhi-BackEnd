using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Authorization;

namespace QuanLyThieuNhi.Persistence.Seed;

public static class AuthorizationSeeder
{
    public static async Task SeedAsync(
        AppDbContext context, RoleManager<Role> roleManager, CancellationToken ct = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(ct);

        var admin = await EnsureRoleAsync(roleManager, AppRoles.Admin, "Quản trị viên", ct);
        await EnsureRoleAsync(roleManager, AppRoles.SubAdmin, "Quản trị viên phụ", ct);
        await EnsureRoleAsync(roleManager, AppRoles.User, "Người dùng", ct);

        var actions = new (string Id, string Name)[]
        {
            (ActionIds.View, "Xem"),
            (ActionIds.Create, "Thêm"),
            (ActionIds.Update, "Cập nhật"),
            (ActionIds.Delete, "Xóa"),
            (ActionIds.Approve, "Duyệt"),
            (ActionIds.Import, "Nhập"),
            (ActionIds.Export, "Xuất"),
            (ActionIds.CheckIn, "Điểm danh"),
            (ActionIds.Correct, "Chỉnh điểm danh"),
            (ActionIds.Transfer, "Chuyển lớp"),
            (ActionIds.ManageView, "Xem quản trị"),
            (ActionIds.CheckInCatechist, "Điểm danh giáo lý viên"),
            (ActionIds.Report, "Xem báo cáo điểm danh")
        };
        var functions = new (string Id, string Name)[]
        {
            (FunctionIds.GiaoLyVien, "Giáo lý viên"),
            (FunctionIds.Lop, "Lớp"),
            (FunctionIds.ThieuNhi, "Thiếu nhi"),
            (FunctionIds.NamHoc, "Năm học"),
            (FunctionIds.GhiDanh, "Ghi danh"),
            (FunctionIds.LichDiemDanh, "Lịch điểm danh"),
            (FunctionIds.BuoiDiemDanh, "Buổi điểm danh"),
            (FunctionIds.PhanCongGiaoLyVien, "Phân công giáo lý viên")
        };
        var links = new (string FunctionId, string ActionId)[]
        {
            (FunctionIds.GiaoLyVien, ActionIds.View),
            (FunctionIds.GiaoLyVien, ActionIds.Create),
            (FunctionIds.GiaoLyVien, ActionIds.Update),
            (FunctionIds.GiaoLyVien, ActionIds.Delete),
            (FunctionIds.GiaoLyVien, ActionIds.Import),
            (FunctionIds.GiaoLyVien, ActionIds.Export),
            (FunctionIds.Lop, ActionIds.View),
            (FunctionIds.Lop, ActionIds.Create),
            (FunctionIds.Lop, ActionIds.Update),
            (FunctionIds.Lop, ActionIds.Delete),
            (FunctionIds.Lop, ActionIds.Import),
            (FunctionIds.Lop, ActionIds.Export),
            (FunctionIds.ThieuNhi, ActionIds.View),
            (FunctionIds.ThieuNhi, ActionIds.Create),
            (FunctionIds.ThieuNhi, ActionIds.Update),
            (FunctionIds.ThieuNhi, ActionIds.Delete),
            (FunctionIds.ThieuNhi, ActionIds.Import),
            (FunctionIds.ThieuNhi, ActionIds.Export),
            (FunctionIds.NamHoc, ActionIds.View),
            (FunctionIds.NamHoc, ActionIds.Create),
            (FunctionIds.NamHoc, ActionIds.Update),
            (FunctionIds.NamHoc, ActionIds.Delete),
            (FunctionIds.GhiDanh, ActionIds.View),
            (FunctionIds.GhiDanh, ActionIds.Create),
            (FunctionIds.GhiDanh, ActionIds.Update),
            (FunctionIds.GhiDanh, ActionIds.Delete),
            (FunctionIds.LichDiemDanh, ActionIds.View),
            (FunctionIds.LichDiemDanh, ActionIds.Create),
            (FunctionIds.LichDiemDanh, ActionIds.Update),
            (FunctionIds.LichDiemDanh, ActionIds.Delete),
            (FunctionIds.BuoiDiemDanh, ActionIds.View),
            (FunctionIds.BuoiDiemDanh, ActionIds.CheckIn),
            (FunctionIds.BuoiDiemDanh, ActionIds.Correct),
            (FunctionIds.BuoiDiemDanh, ActionIds.Report),
            (FunctionIds.BuoiDiemDanh, ActionIds.CheckInCatechist),
            (FunctionIds.BuoiDiemDanh, ActionIds.ManageView),
            (FunctionIds.BuoiDiemDanh, ActionIds.Create),
            (FunctionIds.BuoiDiemDanh, ActionIds.Update),
            (FunctionIds.PhanCongGiaoLyVien, ActionIds.View),
            (FunctionIds.PhanCongGiaoLyVien, ActionIds.Create),
            (FunctionIds.PhanCongGiaoLyVien, ActionIds.Delete),
            (FunctionIds.PhanCongGiaoLyVien, ActionIds.Update),
            (FunctionIds.GhiDanh, ActionIds.Transfer)
        };

        var actionIds = await context.Actions.Select(action => action.Id).ToHashSetAsync(ct);
        context.Actions.AddRange(actions
            .Select((action, index) => new SystemAction
            {
                Id = action.Id,
                Name = action.Name,
                SortOrder = index + 1,
                IsActive = true
            })
            .Where(action => !actionIds.Contains(action.Id)));

        var functionIds = await context.Functions.Select(function => function.Id).ToHashSetAsync(ct);
        context.Functions.AddRange(functions
            .Select((function, index) => new Function
            {
                Id = function.Id,
                Name = function.Name,
                SortOrder = index + 1,
                IsActive = true
            })
            .Where(function => !functionIds.Contains(function.Id)));

        var existingLinks = await context.ActionInFunctions
            .Select(link => new { link.FunctionId, link.ActionId })
            .ToListAsync(ct);
        var linkKeys = existingLinks.Select(link => (link.FunctionId, link.ActionId)).ToHashSet();
        context.ActionInFunctions.AddRange(links
            .Where(link => !linkKeys.Contains(link))
            .Select(link => new ActionInFunction
            {
                FunctionId = link.FunctionId,
                ActionId = link.ActionId
            }));

        var existingGrants = await context.Permissions
            .Where(permission => permission.RoleId == admin.Id)
            .Select(permission => new { permission.FunctionId, permission.ActionId })
            .ToListAsync(ct);
        var grantKeys = existingGrants.Select(grant => (grant.FunctionId, grant.ActionId)).ToHashSet();
        context.Permissions.AddRange(links
            .Where(link => !grantKeys.Contains(link))
            .Select(link => new Permission
            {
                RoleId = admin.Id,
                FunctionId = link.FunctionId,
                ActionId = link.ActionId
            }));

        await context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static async Task<Role> EnsureRoleAsync(
        RoleManager<Role> roleManager, string name, string description, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var role = await roleManager.FindByNameAsync(name);
        if (role is not null)
        {
            return role;
        }

        role = new Role { Name = name, Description = description, IsActive = true };
        var result = await roleManager.CreateAsync(role);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(error => error.Code));
            throw new InvalidOperationException($"Khởi tạo role {name} thất bại. {errors}");
        }

        return role;
    }
}
