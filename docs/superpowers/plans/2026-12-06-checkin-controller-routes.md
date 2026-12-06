# Phân bổ lại controller và route của CheckInApp

Mục tiêu là đưa các thao tác về controller sở hữu nghiệp vụ và cung cấp route ngắn. Các URL CheckInApp Web đã dùng tiếp tục phục vụ cùng payload, chính sách cookie, CSRF và quyền. Các route Android hiện hành tiếp tục dùng hợp đồng riêng.

## Thiết kế đã chọn

1. Dùng CRUD hồ sơ trên `/api/ThieuNhi` và `/api/GiaoLyVien` khi bên gọi dùng hợp đồng API hồ sơ. Gom các action danh mục Web vào cùng file controller. Giữ các action tương thích cần trả DTO Web, lọc thiếu nhi theo lớp và năm học, hoặc kiểm tra quyền riêng.
2. Đặt thao tác quét theo loại người ở controller hồ sơ. Đặt in và cấp QR theo buổi ở controller QR. Dùng chung kiểm tra quyền hồ sơ và xác nhận người đó thuộc danh sách buổi cho QR và ảnh theo buổi.
3. Đặt lịch tuần ở controller lịch, chuyển lớp ở controller ghi danh và báo cáo ở controller báo cáo. Giữ sinh buổi, danh sách người, chỉnh điểm danh và ảnh theo buổi cùng nhóm. Danh mục tổng hợp và bố cục cá nhân tiếp tục phục vụ màn vận hành Web.

## Triển khai và nghiệm thu

- [x] Gom hai nhóm catalog vào file controller hồ sơ. Xác nhận route CRUD, hợp đồng Web, quyền và đường dẫn trả về sau khi tạo hồ sơ.
- [x] Chuyển quét và API thẻ QR. Xác nhận loại người được chọn, quyền riêng của giáo lý viên, người ngoài danh sách, lượt quét gửi lại và cấp thẻ.
- [x] Chuyển lịch tuần, chuyển lớp và báo cáo. Kiểm tra route cũ và ngắn sử dụng cùng phạm vi lớp, ngày hiệu lực, hợp đồng trả lỗi và dữ liệu trả về.
- [x] Đối chiếu các mô-đun Danh mục, Lịch và buổi điểm danh, Điểm danh và QR, Báo cáo, Thiết lập Web. So khớp URL với các caller hiện tại của CheckInApp.
- [x] Build Release và chạy bộ test với SQL Server LocalDB trên database thử nghiệm do fixture tạo. Kiểm tra diff và sửa các lỗi ghi nhận trước khi bàn giao.
