using Microsoft.AspNetCore.Identity;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Authorization;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Persistence.Identity
{
    public sealed class IdentitySeeder(UserManager<ApplicationUser> users, RoleManager<Role> roles)
    {
        public async Task CreateFirstAdminAsync(string userName, string password)
        {
            var existingUser = await users.FindByNameAsync(userName);

            if (existingUser is not null)
            {
                if (await users.IsInRoleAsync(existingUser, AppRoles.Admin)) return;
                throw new InvalidOperationException("Tài khoản khởi tạo chưa có Role Admin");
            }

            if (!await roles.RoleExistsAsync(AppRoles.Admin))
                EnsureSucceeded(await roles.CreateAsync(new Role { Name = AppRoles.Admin }));

            var admin = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = userName
            };

            EnsureSucceeded(await users.CreateAsync(admin, password));
            EnsureSucceeded(await users.AddToRoleAsync(admin, AppRoles.Admin));
        }

        private static void EnsureSucceeded(IdentityResult result)
        {
            if (!result.Succeeded)
            {
                var codes = string.Join(", ", result.Errors.Select(error => error.Code));
                throw new InvalidOperationException($"Khởi tạo Admin thất bại. {codes}");
            }
        }
    }
}
