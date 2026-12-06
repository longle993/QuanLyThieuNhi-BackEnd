namespace QuanLyThieuNhi.Application.Commands.Android;

public sealed class AndroidFailure(int status, string code, string message) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;

    public static AndroidFailure Unauthorized() => new(401, "UNAUTHORIZED", "Phiên hoặc thông tin đăng nhập không hợp lệ.");
    public static AndroidFailure Forbidden() => new(403, "FORBIDDEN", "Bạn không có quyền thực hiện thao tác này.");
    public static AndroidFailure Validation(string message) => new(400, "VALIDATION_ERROR", message);
}
