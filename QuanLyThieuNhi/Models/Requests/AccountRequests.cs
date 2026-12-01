namespace QuanLyThieuNhi.Models.Requests;

public record RequestCreateAccountDto(
    string UserName,
    string Password,
    string ConfirmPassword,
    string? Email,
    string? PhoneNumber);
