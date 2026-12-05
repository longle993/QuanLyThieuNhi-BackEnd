# Chuyển các màn hình Web sang QuanLyThieuNhi

Web mới hoàn thiện trong trang CheckInOps, dùng cookie Identity và antiforgery của QuanLyThieuNhi. Mỗi endpoint kiểm quyền và phạm vi trước khi trả dữ liệu hoặc ghi. Khi cấu hình Web sử dụng QuanLyThieuNhi, trang gốc mở trang mới. Cho phép giữ ứng dụng cũ trong các bản build chưa bật chuyển đổi.

| Nhóm | Luồng đích |
| --- | --- |
| Danh mục | Quản lý năm, lớp, thiếu nhi, giáo lý viên qua nghiệp vụ QuanLyThieuNhi. Dùng đúng template Excel theo phiên bản. |
| Tài khoản | Quản lý hồ sơ Identity, quyền, kích hoạt và mật khẩu. |
| Điểm danh và thẻ | Quét theo buổi bằng cùng ca sử dụng Android. In thẻ lấy QR từ QuanLyThieuNhi và giữ quy tắc cấp lại. |
| Tổng quan | Tóm tắt buổi và số liệu hiện có trên API vận hành. |
| Các luồng còn lại | Đối chiếu đầy đủ báo cáo lịch cá nhân, xóa hàng loạt, ảnh hồ sơ, tuỳ biến dashboard và cấu hình thương hiệu. Xác nhận từng luồng trước khi cắt backend cũ. |

Các API giai đoạn 1–3 giữ hợp đồng. Không phát hành hoặc chuyển dữ liệu trong lượt sửa source.
