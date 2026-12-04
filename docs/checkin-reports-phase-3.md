# Báo cáo điểm danh Web giai đoạn 3

Chạy `AuthorizationSeeder` để đăng ký `BUOI_DIEM_DANH:REPORT` và cấp quyền này cho vai trò Admin. Tài khoản sử dụng báo cáo cần cả quyền `BUOI_DIEM_DANH:MANAGE_VIEW` và `BUOI_DIEM_DANH:REPORT`. Giai đoạn này không cần migration mới.

- `GET /api/checkin-ops/reports/attendance` trả số lượt dự kiến, có mặt và vắng theo hồ sơ.
- `GET /api/checkin-ops/reports/timing` trả lượt đi muộn hoặc về sớm. Có thể truyền `violation=late` hoặc `violation=early`.

Cả hai route dùng phiên cookie của `/checkin-ops`. Truyền `yearId`, `fromDate` và `untilDate` theo ngày Việt Nam. Khoảng báo cáo gồm cả hai ngày và tối đa 92 ngày. Có thể thêm `classId`, `personType=Student|Catechist`, `page` và `pageSize`. Mặc định trang 1 và 25 dòng. Kích thước trang tối đa 200 dòng. Các tổng áp dụng cho mọi hàng khớp bộ lọc trước khi phân trang.

Báo cáo dùng roster snapshot của buổi đã đóng, chưa hủy. Trạng thái và thời gian chỉnh gần nhất được tính trong lần truy vấn kế tiếp. Việc chuyển lớp hoặc đổi tên trong danh mục giữ nguyên lịch sử snapshot. Với quyền quản trị, một lớp đã xóa khỏi danh mục vẫn có thể được lọc theo ID khi còn snapshot trong năm học. Người dùng khác chỉ thấy các buổi nằm trong thời gian phân công.
