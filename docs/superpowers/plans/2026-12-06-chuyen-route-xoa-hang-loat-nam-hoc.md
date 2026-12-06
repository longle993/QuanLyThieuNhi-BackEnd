# Kế hoạch chuyển route xóa hàng loạt năm học

Theo [spec](../specs/2026-12-06-chuyen-route-xoa-hang-loat-nam-hoc.md).

1. Sửa test HTTP năm học để kiểm chứng route mới, URL cũ, CSRF, quyền và tính nguyên tử của lô. Thêm kiểm chứng Web cho hai thao tác qua API client. Chạy đỏ trước khi sửa sản phẩm.
2. Chuyển hai route trên `NamHocController.Catalog`, giữ filter và command. Chuyển caller trong `CheckInOpsCatalog` và cập nhật tài liệu tích hợp Web.
3. Đối chiếu diff với spec qua review độc lập. Chạy build Release, toàn bộ test LocalDB, test và build Web, rồi ghi kết quả.

Test đỏ trước triển khai. Hai ca HTTP nhận `404` tại route mới. Ca Web thất bại vì chưa có hàm gửi yêu cầu xóa hàng loạt năm học đến route chuẩn.

Khi gỡ route con dưới `/api/NamHoc/catalog`, `POST /api/NamHoc/catalog` trả `405`. Test CRUD ghi nhận mã này cho đường dẫn đã bỏ. Mọi URL cũ của hai thao tác xóa hàng loạt đều trả `404`.

Kết quả sau triển khai. Build Release và build Web thành công. Backend đạt 103/103 ca với SQL Server LocalDB, 0 ca bị bỏ qua. Web đạt 19/19 ca. Review độc lập xác nhận route, quyền, CSRF, giao dịch xóa và caller Web. Đã bổ sung ca từ chối khi thiếu riêng từng quyền theo phát hiện review.
