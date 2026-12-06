# Hợp nhất Excel lớp

## Thiết kế

Giữ bốn action Excel trong `LopController.Excel.cs` và dùng trực tiếp từ CheckInApp Web, theo mẫu Thiếu nhi và Giáo lý viên. Gỡ các action Excel Web trùng trong `LopController.Catalog.cs` để còn một đường gọi cho mỗi thao tác.

| Thao tác | Đường dẫn | Đầu vào và kết quả |
| --- | --- | --- |
| Tải mẫu | `GET /api/Lop/import/template` | `templateId`; trả tệp Excel |
| Kiểm tra tệp | `POST /api/Lop/import/validate` | Multipart `file`, query `templateId`, `namHocId`, `mode`; trả `ApiResult` |
| Nhập dữ liệu | `POST /api/Lop/import` | Như kiểm tra tệp, thêm header `Idempotency-Key`; trả `ApiResult` |
| Xuất Excel | `GET /api/Lop/export` | `templateId`, `namHocId`, bộ lọc tùy chọn `phanNganh`, `status`; trả tệp Excel |

Giữ quyền Import và Export của route chuẩn. Cả hai request POST yêu cầu token CSRF. Tải mẫu và xuất Excel gọi GET. Giữ giới hạn upload, kiểm tra quyền xóa khi nhập chế độ Replace, idempotency của lệnh nhập và các kiểu phản hồi hiện tại.

CheckInApp Web dùng route chuẩn và gửi `namHocId` khi kiểm tra, nhập, xuất. Proxy Vite đã chuyển `/api/Lop` sang QuanLyThieuNhi từ đợt CRUD. Hai nhóm alias Excel `/api/checkin-ops/catalog-admin/classes/*` và `/api/Lop/catalog/*` trả `404` cho bốn thao tác đã chuyển. Các URL xem trước xóa và xóa hàng loạt của lớp tiếp tục phục vụ Web.

## Nghiệm thu

- HTTP qua LocalDB kiểm tra tải mẫu, kiểm tra tệp, nhập, xuất và alias Excel cũ; thiếu CSRF ở cả hai POST trả `400 INVALID_CSRF`.
- Test Web kiểm tra đường dẫn, tên query, multipart và header khi nhập. Kiểm tra caller Web thực sự dùng đường dẫn chuẩn. Các thao tác xóa hàng loạt tiếp tục dùng URL catalog.
- Build và chạy bộ test backend và Web. Triển khai Web và backend cùng đợt.

Việc phân bổ các API còn lại trong CheckInOps được xử lý riêng sau khi xác nhận controller đích.
