# Dọn mã nguồn sau khi dựng Graphify

- Dựng Graphify trước và sau thay đổi. Đối chiếu ứng viên qua tham chiếu C#, OpenAPI, điểm chạy ngầm, cấu hình và caller liên quan. Ví dụ, `PhanNganhExtensions` được gọi qua phương thức mở rộng trong Excel và DTO lớp.
- Gỡ `Class1.cs` rỗng. Theo xác nhận của người dùng, gỡ API demo `GET /WeatherForecast`, DTO và file `.http` chỉ gọi API demo. URL này trả `404` và biến mất khỏi OpenAPI.
- Dùng một chỗ tạo khóa giao dịch theo lớp, giữ nguyên dạng `attendance-class:{id:D}`. Dùng một chỗ băm chuỗi UTF-8 SHA-256 của luồng Android, giữ hex chữ hoa và khả năng đọc dữ liệu đã lưu. Dùng factory chung cho lỗi `400 VALIDATION_ERROR` tại các chỗ đã có cùng mã và status.
- Dùng chung phần kiểm tra quyền và chuyển command cho xem trước và xóa danh mục hàng loạt ở bốn controller. Dùng chung phần kiểm tra hồ sơ và đọc, cập nhật, xóa ảnh đại diện giữa Thiếu nhi và Giáo lý viên. Giữ thứ tự kiểm tra, tham số loại người ở URL cũ của Thiếu nhi và các route ảnh theo buổi.
- Giữ hợp đồng các API nghiệp vụ, payload, CSRF, phân quyền, class lock và dữ liệu lưu. Luồng kích hoạt tài khoản Web và Android đã dùng chung command, với request riêng cho hai hợp đồng HTTP.
