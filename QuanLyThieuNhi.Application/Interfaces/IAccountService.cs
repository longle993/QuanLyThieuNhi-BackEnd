using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Interfaces
{
    public interface IAccountService
    {
        Task<Guid> CreateAsync(string UserName, string Password, string ConfirmPassword, string? Email, string? PhoneNumber, CancellationToken ct);
        Task<AccountDto?> GetByIdAsync(Guid id, CancellationToken ct);
        Task<AssignGiaoLyVienResult> AssignGiaoLyVienAsync(Guid userId, Guid giaoLyVienId, CancellationToken ct);
    }
}
