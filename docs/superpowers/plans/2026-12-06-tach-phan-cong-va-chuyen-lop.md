# Kế hoạch tách phân công giáo lý viên và chuyển lớp

Theo [spec](../specs/2026-12-06-tach-phan-cong-va-chuyen-lop.md).

1. Chạy baseline HTTP LocalDB. Thêm test kiến trúc cho hai nhóm request và phần danh mục còn lại. Xác nhận các test kiến trúc đỏ trước khi di chuyển mã.
2. Tách request API, MediatR và service theo nhóm giáo lý viên và ghi danh. Cập nhật DI. Giữ nguyên logic, hợp đồng HTTP và đường gọi Web.
3. Chạy build Release, toàn bộ test LocalDB và test Web. Review độc lập đối chiếu spec, quyền, giao dịch và caller.

Baseline đạt 15/15 ca HTTP LocalDB. Ba test kiến trúc đỏ đúng kỳ vọng vì request vẫn thuộc nhóm `CheckInOps` và `IOpsPeople` vẫn có các phương thức ngoài danh mục.

Sau refactor, build Release thành công với 0 lỗi và 0 cảnh báo. Backend đạt 106/106 ca với SQL Server LocalDB, 0 ca bỏ qua. Web đạt 19/19 ca. Review độc lập xác nhận logic, khóa và giao dịch giữ nguyên. Đã kiểm tra thêm GET danh sách phân công, PUT thành công và PUT thiếu CSRF qua URL Web đang dùng.
