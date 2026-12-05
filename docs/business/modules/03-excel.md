# Excel danh mục

Mỗi lần tải mẫu, kiểm tra file nhập, xác nhận nhập hoặc xuất cần xác định templateId cho đúng danh mục và chiều xử lý. Mẫu hiện có gồm giáo lý viên (`001`), thiếu nhi (`002`) và lớp (`003`). Mẫu nhập và mẫu xuất có định nghĩa riêng. Mẫu cơ sở quy định phần trình bày chung, mẫu riêng xác định cột, nguồn dữ liệu và điều kiện kiểm tra.

Bảng đăng ký template lưu phiên bản sử dụng. Khi định nghĩa thay đổi và phiên bản mới có hiệu lực, người nhập tải mẫu mới, chuyển dữ liệu sang mẫu đó rồi nhập lại. Khi đổi mẫu theo nhu cầu nghiệp vụ, rà soát tên cột, khóa nhận diện, trường bắt buộc và dữ liệu mẫu đại diện.

- **Không chép đè** giữ bản ghi hiện có và bỏ qua dòng trùng theo khóa nghiệp vụ của mẫu.
- **Chép đè** xóa và chèn lại bản ghi trùng với cùng ID, theo quy tắc của danh mục. Với hồ sơ người, dùng ID từ file xuất để xác định người cần thay. Hệ thống giữ mã QR và các liên kết lịch sử theo quy tắc của từng danh mục. Nhập thiếu nhi có thể cập nhật lớp trong năm đã chọn.

Đọc kết quả để phân biệt dòng thành công, bị bỏ qua hoặc có lỗi. Kiểm tra lịch sử điểm danh và thẻ đã phát nếu nhập lại hồ sơ đang sử dụng.

Liên quan [danh mục](02-danh-muc.md), [quy tắc Excel chi tiết](../../references/excel-import-export.md).
