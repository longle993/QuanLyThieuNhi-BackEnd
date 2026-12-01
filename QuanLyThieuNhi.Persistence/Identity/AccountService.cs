using Microsoft.AspNetCore.Identity;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace QuanLyThieuNhi.Persistence.Identity
{
    public class AccountService(UserManager<ApplicationUser> userManager, AppDbContext context) : IAccountService
    {
        public async Task<AssignGiaoLyVienResult> AssignGiaoLyVienAsync(Guid userId, Guid giaoLyVienId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            var user = await userManager.FindByIdAsync(userId.ToString());
            if (user is null)
            {
                return AssignGiaoLyVienResult.AccountNotFound;
            }

            if (user.GiaoLyVienId == giaoLyVienId) return AssignGiaoLyVienResult.Assigned;

            if (!await context.GiaoLyViens.AnyAsync(x => x.Id == giaoLyVienId, ct))
                return AssignGiaoLyVienResult.GiaoLyVienNotFound;

            if (user.GiaoLyVienId.HasValue) return AssignGiaoLyVienResult.AccountAlreadyLinked;

            if (await userManager.Users.AnyAsync(x => x.GiaoLyVienId == giaoLyVienId, ct))
                return AssignGiaoLyVienResult.GiaoLyVienAlreadyLinked;

            user.GiaoLyVienId = giaoLyVienId;
            try
            {
                var result = await userManager.UpdateAsync(user);

                if (result.Succeeded) return AssignGiaoLyVienResult.Assigned;
                if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
                {
                    return AssignGiaoLyVienResult.ConcurrentUpdate;
                }

                throw new InvalidOperationException("Không thể cập nhật liên kết tài khoản");
            }
            catch (DbUpdateException ex) when (AppDbContext.IsForeignKeyConflict(ex, AppDbContext.GiaoLyVienAccountConstraint))
            {
                return AssignGiaoLyVienResult.GiaoLyVienNotFound;
            }
            catch(DbUpdateException ex) when (
                ex.InnerException is SqlException sqlException && (sqlException.Number is 2601 or 2627)
                && sqlException.Message.Contains("IX_AspNetUsers_GiaoLyVienId", StringComparison.OrdinalIgnoreCase))
            {
                return AssignGiaoLyVienResult.GiaoLyVienAlreadyLinked;
            }
        }

        public async Task<Guid> CreateAsync(string UserName, string Password, string ConfirmPassword, string? Email, string? PhoneNumber, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            var user = new ApplicationUser
            {
                UserName = UserName.Trim(),
                Email = Email?.Trim(),
                PhoneNumber = PhoneNumber?.Trim()
            };

            var result = await userManager.CreateAsync(user, Password);
            if (result.Succeeded) return user.Id;

            var errors = result.Errors.Select(
                error => new ApiResultError(error.Code == nameof(IdentityErrorDescriber.DuplicateUserName) ? 
                    ApiResultErrorCodes.Conflict : ApiResultErrorCodes.ModelValidation, error.Description)).ToArray();
            
            throw new AccountCreationException(errors);
        }

        public async Task<AccountDto?> GetByIdAsync(Guid id, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var user = await userManager.FindByIdAsync(id.ToString());

            return user is null ? null : new AccountDto(user.Id, user.UserName, user.Email, user.PhoneNumber, user.GiaoLyVienId);
        }
    }
}
