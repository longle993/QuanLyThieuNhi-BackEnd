# Kế hoạch hợp nhất CRUD lớp

Tham chiếu [spec đã chốt](../specs/2026-12-06-hop-nhat-crud-lop.md).

## 1. Khóa tiêu chí và test đỏ

- Kiểm tra spec và kế hoạch cùng mô tả đúng route, quyền, CSRF, mã lỗi và các URL giữ lại.
- Viết kiểm thử HTTP cho route gốc, alias CRUD đã bỏ, quyền theo từng thao tác, CSRF, lọc năm học, `201 Location`, `204`, `404` và `409`. Kiểm tra dữ liệu phụ thuộc còn nguyên.
- Viết kiểm thử Web cho cả danh mục lớp và bộ chọn lớp thiếu nhi, truy vấn `namHocId`, đọc `ApiResult.data`, proxy và CSRF. Kiểm tra Excel và xóa hàng loạt vẫn dùng route riêng.
- Chạy và ghi nhận test đỏ vì khác hành vi đích. Sau đó khóa tiêu chí và assertions. Mọi chỉnh sửa test về sau cần giải thích bằng spec.

Kết quả khóa test. Backend LocalDB có 7 ca đạt, 2 ca đỏ đúng dự kiến. Tạo lớp thiếu CSRF đang trả `201`; xóa lớp còn ghi danh chưa trả mã `CATALOG_DELETE_BLOCKED`. Web có 1 ca đạt, 2 ca đỏ vì thiếu hàm lấy danh sách lớp theo route chuẩn và proxy định tuyến sai `/api/Lop?namHocId=...`.

## 2. Chuyển backend

- Gỡ năm action CRUD Web của `LopController.Catalog.cs`; giữ Excel và xóa hàng loạt. Giữ policy ở `LopController.cs` và thêm CSRF cho các thao tác ghi.
- Dùng kiểm tra phụ thuộc catalog trong cùng giao dịch xóa. Phân biệt lớp không tồn tại trên route đơn với lớp có phụ thuộc. Giữ hành vi preview và commit hàng loạt hiện tại.
- Chạy bộ test backend đã khóa và sửa sai lệch đến khi xanh.

## 3. Chuyển CheckInApp Web

- Cập nhật hai caller sang `/api/Lop`, đọc `ApiResult.data`. Giữ URL Excel và xóa hàng loạt.
- Định tuyến `/api/Lop` qua proxy QuanLyThieuNhi cho dev và preview. Chạy bộ test Web đã khóa.

## 4. Đối chiếu và nghiệm thu

- Reviewer kiểm tra từng tiêu chí spec trên diff, test và dây chuyền gọi thực tế. Senior dev sửa phát hiện, rồi reviewer kiểm tra lại.
- Chạy build Release, toàn bộ test backend với LocalDB, test JavaScript và build Web. Báo kết quả và yêu cầu triển khai đồng thời.

Kết quả nghiệm thu. Reviewer đối chiếu bản cuối với spec và không phát hiện điểm chặn. Bộ test đã khóa chuyển xanh với 9 ca HTTP LocalDB và 3 ca Web theo phạm vi. Lượt chạy đầy đủ đạt 98 test backend với LocalDB, 14 test Web và build thành công trên cả hai repo.
