# Kế hoạch chuyển Web CheckInApp sang QuanLyThieuNhi

## Phần đã có trên nhánh triển khai

- [x] Dùng tài khoản đã kích hoạt, quản lý quyền và vai trò từ QuanLyThieuNhi.
- [x] Quản lý năm học, lớp, hồ sơ, phân công và chuyển lớp.
- [x] Dùng mẫu Excel có phiên bản cho lớp, thiếu nhi và giáo lý viên.
- [x] Xem buổi và danh sách, quét hoặc in thẻ, chỉnh điểm danh và xem nhật ký.
- [x] Xem báo cáo và lịch sử theo người, tải CSV.
- [x] Lưu bố cục theo tài khoản và quản lý nhận diện Web. Thêm ảnh hồ sơ từ danh sách buổi.
- [x] Chuẩn bị chế độ mở Web QuanLyThieuNhi ở trang chủ.

## Nghiệm thu trên dữ liệu đại diện

- [ ] Kiểm tra quản trị viên, giáo lý viên đúng lớp, giáo lý viên ngoài lớp và tài khoản ngừng hoạt động.
- [ ] Đối chiếu năm, lớp, ghi danh, phân công và danh sách buổi trước và sau ngày chuyển lớp.
- [ ] Tải mẫu hiện hành, kiểm tra file mẫu cũ, nhập trùng với cả hai chế độ và đối chiếu lịch sử sau khi nhập.
- [ ] Quét thẻ giấy đang dùng trên Web và Android. Kiểm tra camera, in thử, chọn sai nhóm, lượt lặp và người ngoài danh sách.
- [ ] Đối chiếu báo cáo cùng kỳ, gồm người vắng, thiếu giờ ra, lượt đã chỉnh, buổi hủy và lớp chuyển giữa kỳ.
- [ ] Thử ảnh hồ sơ và logo trong môi trường sẽ dùng, kiểm tra dữ liệu còn sau khi khởi động lại.
- [ ] Kiểm kê dữ liệu từ hệ thống cũ cần chuyển, gồm ảnh, bố cục và cấp quyền. Đối soát theo danh sách hồ sơ thực tế.

## Phần chênh lệch cần xử lý hoặc chốt khi nghiệm thu

- [ ] Chốt nhu cầu Excel cho năm học. Bộ mẫu hiện hành dành cho lớp, thiếu nhi và giáo lý viên.
- [ ] Chốt có cần bảng chuyên cần tháng dạng ô màu như Web cũ. Web mới có báo cáo tổng hợp và lịch sử cá nhân dạng danh sách.
- [ ] Chốt cách xử lý các thao tác quản trị cũ gồm xóa vai trò, gỡ hoặc đổi liên kết giáo lý viên và xem nhật ký hồ sơ tài khoản. Luồng hiện hành cấp tài khoản chủ động theo yêu cầu dùng tài khoản đã kích hoạt.
- [ ] Chốt có cần thao tác ảnh trực tiếp trên màn danh mục. Web hiện hiển thị và chỉnh ảnh trong danh sách buổi theo quyền.

## Đổi trang chủ sau nghiệm thu

- [ ] Áp migration vào cơ sở dữ liệu đích đã được xác nhận. Chuẩn bị lưu trữ bền vững cho ảnh và nhận diện.
- [ ] Bật chế độ trang chủ QuanLyThieuNhi cho gói Web cần triển khai. Kiểm tra đăng nhập và đường dẫn API cùng origin.
- [ ] Đổi lưu lượng sau khi duyệt nghiệp vụ, kiểm tra lại các luồng ưu tiên và theo dõi lỗi.
- [ ] Nếu cần quay lui trang chủ, khôi phục cấu hình Web trước đó và đối soát các lượt mới đã ghi trong thời gian chuyển đổi.
