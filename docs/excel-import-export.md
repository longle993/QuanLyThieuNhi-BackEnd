# Nhập và xuất danh mục bằng Excel

Các route dưới đây dùng cho `/api/Lop`, `/api/GiaoLyVien` và `/api/ThieuNhi`.

| Thao tác | Đường dẫn | Quyền |
| --- | --- | --- |
| Tải mẫu | `GET /import/template` | `IMPORT` |
| Kiểm tra file | `POST /import/validate` | `IMPORT`, thêm `DELETE` nếu chọn `Replace` |
| Xác nhận nhập | `POST /import` | `IMPORT`, thêm `DELETE` nếu chọn `Replace` |
| Xuất danh sách | `GET /export` | `EXPORT` |

## Nhập

1. Tải mẫu và điền dữ liệu vào các cột được cung cấp. Dùng file `.xlsx` tối đa 5 MB và 2.000 dòng dữ liệu. Định dạng số điện thoại là văn bản.
2. Gửi file trong trường multipart `file` tới endpoint kiểm tra. Với Lớp và Thiếu nhi, truyền `namHocId` qua query. Chọn `mode=Skip` (mặc định) hoặc `mode=Replace`.
3. Xem kết quả theo từng dòng. Chế độ `Skip` giữ bản ghi đã có. Chế độ `Replace` xóa và chèn lại bản ghi trùng với cùng ID. Với hồ sơ người, giữ cột `ID` từ file xuất để xác định đúng bản ghi cần thay. Để trống ID khi tạo hồ sơ mới.
4. Xác nhận bằng cách gửi lại file và các tham số tới endpoint nhập, kèm header `Idempotency-Key` do ứng dụng gọi sinh. Dùng lại đúng khóa, file, năm học và chế độ khi gửi lại cùng yêu cầu. Báo cáo nhập cho biết số dòng tạo mới, thay thế, bỏ qua và lỗi.

Thay thế lớp giữ danh sách ghi danh. Thay thế giáo lý viên giữ liên kết tài khoản và mã QR. Thay thế thiếu nhi giữ mã QR và lịch sử ghi danh, đồng thời áp dụng lớp trong file cho năm đang nhập. Hệ thống kiểm tra lại trước khi lưu và hoàn tác toàn bộ file nếu thao tác ghi thất bại.

## Xuất

- **Lớp** cần `namHocId`, có thể lọc theo `phanNganh` và `status`.
- **Giáo lý viên** có thể lọc theo `status`.
- **Thiếu nhi** cần `namHocId`, có thể lọc theo `phanNganh`, `lopId` và `status`. Lớp trong file lấy từ ghi danh của năm đã chọn. Khi nhập lại theo ID, thông tin hồ sơ được thay ở cấp toàn hệ thống, còn việc xếp lớp áp dụng cho năm đã chọn.

Nếu dùng file xuất để nhập lại, chia danh sách vượt 2.000 dòng thành nhiều file và giữ hàng tiêu đề trong mỗi file.

## Triển khai

Áp dụng migration EF Core cho SQL Server trước khi bật endpoint nhập. Chạy `AuthorizationSeeder` bằng cấu hình `AuthorizationSeed:Enabled` để bổ sung quyền `IMPORT` và `EXPORT` cho ba danh mục. Seeder thêm liên kết quyền và cấp cho vai trò Admin. Phân quyền cho vai trò khác theo nhu cầu sử dụng.
