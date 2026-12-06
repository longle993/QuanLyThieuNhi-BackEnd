# Chuyển route xóa hàng loạt năm học

- Chỉ phục vụ `POST /api/NamHoc/bulk/preview` và `POST /api/NamHoc/bulk/delete` cho hai thao tác. Cả hai đường dẫn cũ dưới `/api/checkin-ops/catalog-admin/years` và `/api/NamHoc/catalog` trả `404`.
- Giữ xác thực cookie, tài khoản hợp lệ, quyền `BuoiDiemDanh.MANAGE_VIEW`, `NamHoc.VIEW`, `NamHoc.DELETE`, CSRF và chính sách không lưu cache cho cả hai thao tác.
- Tiếp tục gửi `{ ids }`, trả kết quả xem trước trực tiếp và trả `204` khi xóa thành công. Khi một mục còn phụ thuộc, thao tác xóa kiểm tra lại trong giao dịch và trả `409 CATALOG_DELETE_BLOCKED`, giữ toàn bộ lô.
- CheckInApp Web chuyển cả hai thao tác năm học sang URL mới qua API client hiện tại. Đường gọi xóa hàng loạt của các danh mục khác giữ nguyên. Triển khai API và Web cùng đợt.
