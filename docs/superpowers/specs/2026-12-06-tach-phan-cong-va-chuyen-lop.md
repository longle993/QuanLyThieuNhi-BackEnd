# Tách phân công giáo lý viên và chuyển lớp

- Hồ sơ giáo lý viên tiếp tục dùng CRUD hiện có. `GiaoLyVienController` sở hữu phân công theo lớp, gồm xem, tạo và sửa. Request API, request MediatR, handler và service của phân công thuộc nhóm giáo lý viên.
- `GhiDanhController` sở hữu chuyển lớp thiếu nhi theo ngày hiệu lực. Request API, request MediatR, handler và service thuộc nhóm ghi danh.
- `OpsPeople` chỉ phục vụ bốn luồng danh mục theo phạm vi điểm danh. Hai nghiệp vụ được tách có DI riêng và dùng lại `CheckInOpsScope`, khóa lớp và quy tắc giao dịch hiện có.
- Giữ nguyên URL, JSON, status, mã lỗi, cookie, CSRF và phân quyền. Các URL tương thích mà CheckInApp Web đang gọi tiếp tục trỏ vào controller nghiệp vụ tương ứng. Giữ lịch sử ghi danh, phân công theo ngày và quy tắc chống chồng lấn.
