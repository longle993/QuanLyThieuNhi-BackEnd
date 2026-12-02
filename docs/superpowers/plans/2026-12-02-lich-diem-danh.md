# Kế hoạch triển khai lịch điểm danh

Thiết kế đã chốt trong [Thiết kế lịch điểm danh](../specs/2026-12-02-lich-diem-danh-design.md). Triển khai theo luồng thêm mới của `csharp-api-template`, dùng ASP.NET Core, MediatR, FluentValidation, EF Core và SQL Server.

- [ ] Viết kiểm thử tạo và đọc trước. Thêm entity, DTO, validators, service, cấu hình EF và migration. Kiểm tra ngày, giờ, thứ suy ra từ ngày, hai cờ đối tượng, `201` và `Location`.
- [ ] Thêm danh sách, tra chi tiết, sửa và xóa. Kiểm tra bộ lọc kết hợp, thứ tự ổn định, `404`, và `UpdatedAt` khi gửi lại cùng dữ liệu.
- [ ] Kiểm tra chồng giờ trong giao dịch qua `IUnitOfWork.SaveSerializableAsync`. Kiểm thử lịch cùng ngày khác nhóm, giờ liền kề, cập nhật bỏ qua chính nó và hai yêu cầu ghi đồng thời.
- [ ] Thêm tạo hàng loạt dùng cùng quy tắc nghiệp vụ. Kiểm tra hai đầu khoảng ngày, danh sách thứ và hoàn tác toàn đợt nếu có xung đột.
- [ ] Thêm quyền, kiểm tra OpenAPI và chạy lại kiểm thử. Kiểm tra migration và phân biệt các ca đã chạy trên SQLite với các ca cần SQL Server.
- [ ] Agent review đối chiếu diff với thiết kế và bảy giai đoạn của `csharp-api-template`. Xử lý phát hiện và chạy lại kiểm tra trước khi bàn giao.
