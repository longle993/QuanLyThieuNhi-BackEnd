# Kế hoạch hợp nhất CRUD năm học

Theo [spec CRUD năm học](../specs/2026-12-06-hop-nhat-crud-nam-hoc.md).

1. Rà spec với route, quyền, dữ liệu phụ thuộc và caller Web hiện tại.
2. Viết ca tích hợp LocalDB và ca Web cho các tiêu chí; cập nhật các fixture đang tạo năm học qua URL cũ. Chạy đỏ và khóa kỳ vọng trước khi sửa mã sản phẩm.
3. Gỡ alias CRUD và gắn CSRF trên ba lệnh ghi. Dùng chung giao dịch xóa catalog để giữ phân biệt `400`, `404` và `409` ở route đơn. Giữ bulk và danh mục vận hành.
4. Chuyển đường gọi Web và ánh xạ `ApiResult.data`. Rà diff với spec, sửa phát hiện review và chạy lại.
5. Chạy build Release, toàn bộ ca LocalDB, test và build Web. Ghi kết quả.

Kết quả khóa test. Backend có 4 ca đạt và 2 ca đỏ đúng mục tiêu. Tạo năm học thiếu CSRF vẫn trả `201`; xóa năm học còn lớp chưa trả mã catalog. Ca JavaScript mới đỏ vì chưa có đường gọi CRUD năm học theo route chuẩn.

Kết quả sau triển khai. Build Release thành công. Backend đạt 103/103 ca với SQL Server LocalDB được bật, 0 ca bị bỏ qua. CheckInApp Web đạt 18/18 ca JavaScript và build Vite thành công. Review độc lập không có phát hiện cần sửa.
