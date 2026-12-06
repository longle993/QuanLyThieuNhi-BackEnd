# Hợp nhất CRUD danh mục lớp

Trạng thái: Đã chốt phương án 1.

## Phạm vi

- `GET /api/Lop?namHocId=...` và `GET /api/Lop/{id}` trả `ApiResult`. Bỏ lọc năm học thì giữ hành vi hiện tại của route gốc.
- `POST /api/Lop` giữ JSON đầu vào, trả `201` với `ApiResult.data.id` và `Location` trỏ đến route chi tiết. `PUT /api/Lop/{id}` và xóa thành công trả `204`.
- Gỡ năm action CRUD từ các URL `/api/checkin-ops/catalog-admin/classes` và `/api/Lop/catalog`. Giữ các route con hiện tại của Excel, xem trước xóa và xóa hàng loạt.
- Yêu cầu CSRF cho `POST`, `PUT`, `DELETE` trên route CRUD chuẩn. Giữ từng quyền hiện tại của `Lop` với `allowActiveAdmin: true`. CRUD chuẩn không yêu cầu thêm `BUOI_DIEM_DANH:MANAGE_VIEW`. CheckInApp Web tiếp tục dùng cookie và CSRF hiện hành.
- Xóa đơn dùng nghiệp vụ `DeleteCatalogItems` cho lớp để kiểm tra ghi danh, buổi, lịch tuần, chuyển lớp và phân công trước khi xóa. Lớp có phụ thuộc trả `409 CATALOG_DELETE_BLOCKED` và giữ dữ liệu. GUID hợp lệ, khác rỗng nhưng không tìm thấy lớp trả `404` ngay trong giao dịch hiện có. Giữ `400` cho GUID rỗng và hành vi khi thiếu ID trong lô xóa.
- Web chuyển cả màn danh mục lớp và danh sách lớp trong màn Thiếu nhi sang `/api/Lop?namHocId=...`, đọc `ApiResult.data`. Cập nhật định tuyến dev và preview sang QuanLyThieuNhi. Web và backend cần triển khai cùng đợt.

## Nghiệm thu

1. Route chuẩn phục vụ danh sách theo năm học, chi tiết, tạo, sửa và xóa với hợp đồng thành công nêu trên. URL `Location` truy cập được bằng GET.
2. Thiếu xác thực hoặc quyền trả mã lỗi theo policy hiện tại. Tài khoản thường có quyền `Lop` tương ứng vẫn thực hiện được khi thiếu `MANAGE_VIEW`. Yêu cầu ghi thiếu CSRF bị từ chối.
3. Các alias CRUD đã bỏ trả `404`. Excel, xem trước xóa và xóa hàng loạt vẫn chạy theo URL hiện tại.
4. Kiểm tra xóa thành công với lớp trống, `404` với ID không tồn tại, `409` và dữ liệu còn nguyên với lớp có lịch sử điểm danh hoặc ghi danh.
5. Kiểm tra Web gửi `namHocId`, đọc `data`, thêm CSRF cho request ghi và giữ đường dẫn Excel, xóa hàng loạt. Build và test cả hai repo, bật LocalDB cho ca tích hợp.

## Ngoài phạm vi

Các nhóm validation đã nêu ở lượt rà Application, CRUD năm học, chuẩn hóa Excel của lớp, thay đổi hợp đồng Android và migration dữ liệu.
