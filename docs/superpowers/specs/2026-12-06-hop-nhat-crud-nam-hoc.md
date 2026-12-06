# Hợp nhất CRUD năm học

Áp dụng chính sách đã chốt cho lớp vào danh mục năm học. Chuyển CheckInApp Web sang cùng hợp đồng với route CRUD chuẩn.

- Chỉ giữ `GET/POST /api/NamHoc` và `GET/PUT/DELETE /api/NamHoc/{id}` cho CRUD. Giữ JSON đầu vào, `ApiResult` cho GET và POST, `201 Created` có `Location` trỏ đến GET chi tiết, `204` cho sửa và xóa thành công.
- Route chuẩn giữ quyền `NamHoc` tương ứng và ngoại lệ cho admin đang hoạt động. Yêu cầu CSRF cho POST, PUT và DELETE. CRUD chuẩn không bổ sung `MANAGE_VIEW`.
- Xóa đơn dùng kiểm tra phụ thuộc catalog trong cùng giao dịch. Năm học có lớp, ghi danh hoặc lịch sử vận hành trả `409 CATALOG_DELETE_BLOCKED` và giữ dữ liệu. ID khác rỗng nhưng không tồn tại trả `404`; GUID rỗng trả `400`.
- Gỡ các alias CRUD `/api/checkin-ops/catalog-admin/years` và `/api/NamHoc/catalog`. Giữ URL xem trước xóa, xóa hàng loạt và `/api/NamHoc/attendance`. Hành vi lỗi của xóa hàng loạt giữ nguyên.
- Màn quản trị năm học gọi `/api/NamHoc`, lấy danh sách từ `ApiResult.data` và tiếp tục gửi CSRF khi ghi. Proxy hiện đã hỗ trợ `/api/NamHoc`. Triển khai Web và backend cùng đợt.

Nghiệm thu qua HTTP với LocalDB và qua test Web. Kiểm tra cả hai nhóm alias CRUD đã gỡ, các lệnh ghi thiếu CSRF, người dùng có quyền năm học nhưng thiếu `MANAGE_VIEW`, phản hồi tạo/sửa/xóa và dữ liệu phụ thuộc còn nguyên. Kiểm tra cửa sổ chọn năm học vận hành và lô xóa vẫn dùng API hiện tại.
