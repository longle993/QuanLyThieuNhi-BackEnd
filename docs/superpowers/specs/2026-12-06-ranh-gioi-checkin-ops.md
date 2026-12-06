# Phân bổ danh mục vận hành và bố cục Web

## Controller đích đã xác nhận

- `GET /api/NamHoc/attendance` trả mảng năm học. `GET /api/Lop/attendance?yearId=...` trả mảng lớp. Giữ cách sắp xếp, bộ lọc và phạm vi phân công hiện tại. Tham số năm học của lớp có thể bỏ trống.
- `GET /api/GiaoLyVien/attendance?yearId=...&classId=...&onDate=...` trả danh sách giáo lý viên cho phân công. Giữ quyền CREATE/UPDATE xem danh sách đang hoạt động, quyền VIEW chỉ xem giáo lý viên đã được phân công vào lớp và danh sách rỗng khi thiếu ba quyền trên. Ngày chọn giới hạn phạm vi của người gọi, không lọc thêm ngày phân công của từng giáo lý viên trả về.
- `GET /api/ThieuNhi/attendance?yearId=...&classId=...&onDate=...` trả danh sách thiếu nhi theo ghi danh và chuyển lớp có hiệu lực vào ngày chọn. Nhánh này đang phục vụ màn chuyển lớp.
- Hai API người theo lớp yêu cầu năm học và lớp hợp lệ, kiểm tra phạm vi lớp theo ngày, mặc định dùng ngày hiện tại khi thiếu `onDate`. Cả bốn API giữ xác thực cookie, quyền vận hành CheckInOps và DTO con của API tổng hợp hiện tại.
- `GET/PUT /api/Dashboard/layout` do `DashboardController` phục vụ. Giữ cấu trúc JSON, quyền, CSRF khi ghi và cách lưu bố cục theo người đăng nhập. Giữ URL `/api/checkin-ops/dashboard-layout` và `/api/DiemDanh/dashboard-layout` làm alias tại controller mới.
- CheckInApp Web ghép bốn kết quả ở phía gọi. Chỉ tải hai danh sách người khi đủ năm học và lớp. Cập nhật đường gọi Dashboard và proxy. Bỏ API tổng hợp `/api/checkin-ops/catalog` và `/api/DiemDanh/catalog`; cập nhật Web và API cùng đợt.
- CheckInOps tiếp tục sở hữu sinh buổi, liệt kê buổi, roster, chỉnh điểm danh và avatar theo buổi. CRUD danh mục và các route Android giữ hợp đồng hiện tại.

## Nghiệm thu

1. Xác nhận quyền và scope ở các API mới, dữ liệu theo ngày, bộ lọc năm học và alias tổng hợp đã bỏ.
2. Xác nhận bố cục mới lưu đúng tài khoản, kiểm tra CSRF và đọc được qua alias đã giữ.
3. Kiểm tra Web định tuyến và ghép dữ liệu đúng. Build và chạy backend LocalDB cùng test và build Web.
