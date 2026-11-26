using QuanLyThieuNhi.Application.Models;

namespace QuanLyThieuNhi.Application.Exceptions;

public sealed class AccountCreationException(IReadOnlyList<ApiResultError> errors)
    : Exception("Không thể tạo tài khoản.")
{
    public IReadOnlyList<ApiResultError> Errors { get; } = errors;
}