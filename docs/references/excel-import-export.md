# Nhập và xuất danh mục bằng Excel

Các route dưới đây dùng cho `/api/Lop`, `/api/GiaoLyVien` và `/api/ThieuNhi`. Truyền `templateId` qua query ở cả bốn route và giữ số 0 ở đầu ID.

| Danh mục | templateId |
| --- | --- |
| Giáo lý viên | `001` |
| Thiếu nhi | `002` |
| Lớp | `003` |

| Thao tác | Đường dẫn | Quyền |
| --- | --- | --- |
| Tải mẫu nhập | `GET /import/template` | `IMPORT` |
| Kiểm tra file | `POST /import/validate` | `IMPORT`, thêm `DELETE` nếu chọn `Replace` |
| Xác nhận nhập | `POST /import` | `IMPORT`, thêm `DELETE` nếu chọn `Replace` |
| Xuất danh sách | `GET /export` | `EXPORT` |

## Nhập

1. Tải mẫu Import, ví dụ `GET /api/GiaoLyVien/import/template?templateId=001`. Điền vào các cột được cung cấp và giữ hàng tiêu đề cùng thuộc tính của workbook. Dùng file `.xlsx` tối đa 5 MB và 2.000 dòng dữ liệu. Định dạng số điện thoại là văn bản.
2. Gửi file trong trường multipart `file` tới endpoint kiểm tra. Với Lớp và Thiếu nhi, truyền `namHocId` qua query. Chọn `mode=Skip` (mặc định) hoặc `mode=Replace`.
3. Xem kết quả theo từng dòng. Chế độ `Skip` giữ bản ghi đã có. Chế độ `Replace` xóa và chèn lại bản ghi trùng với cùng ID. Để thay hồ sơ người, lấy ID từ file xuất và điền vào cột ID của mẫu nhập. Để trống ID khi tạo hồ sơ mới. Với Replace, trường tùy chọn không có trong cấu hình mẫu giữ giá trị cũ. Ô trống thuộc cột có trong mẫu được xử lý theo quy tắc của cột.
4. Gửi cùng file, ID mẫu, năm học và chế độ tới endpoint xác nhận, kèm header `Idempotency-Key` do ứng dụng gọi sinh. Dùng lại đúng khóa cho cùng yêu cầu. Báo cáo cho biết số dòng tạo mới, thay thế, bỏ qua và lỗi.

File xuất có mẫu riêng. Muốn nhập dữ liệu của file xuất, chép các giá trị cần dùng sang mẫu Import hiện hành. API trả `409` khi file thiếu thông tin mẫu, sai mẫu hoặc thuộc phiên bản cũ. Khi đó, tải lại mẫu Import, chuyển dữ liệu sang file mới và sử dụng `Idempotency-Key` mới. Thiếu `templateId` trả `400`, ID không tồn tại cho route và chiều đã chọn trả `404`.

Thay thế lớp giữ danh sách ghi danh. Thay thế giáo lý viên giữ liên kết tài khoản và mã QR. Thay thế thiếu nhi giữ mã QR và lịch sử ghi danh, đồng thời áp dụng lớp trong file cho năm đang nhập. Hệ thống kiểm tra lại phiên bản và dữ liệu trước khi lưu. Thao tác ghi thất bại sẽ hoàn tác toàn bộ file.

## Xuất

- **Lớp** cần `namHocId`, có thể lọc theo `phanNganh` và `status`.
- **Giáo lý viên** có thể lọc theo `status`.
- **Thiếu nhi** cần `namHocId`, có thể lọc theo `phanNganh`, `lopId` và `status`. Lớp trong file lấy từ ghi danh của năm đã chọn. Khi nhập theo ID, thông tin hồ sơ được thay ở cấp toàn hệ thống, còn việc xếp lớp áp dụng cho năm đã chọn.

Nếu cần nhập lại danh sách xuất vượt 2.000 dòng, chia dữ liệu vào nhiều bản sao của mẫu Import hiện hành.

Mẫu nhiều nguồn chỉ dùng các truy vấn mà hệ thống đã đăng ký. Mẫu Thiếu nhi hiện hành giữ phạm vi quyền Thiếu nhi khi lấy lớp qua ghi danh của năm học. Các nguồn bổ sung ngoài phạm vi có sẵn cần khai báo quyền cho từng nguồn.

## Triển khai

Áp dụng migration EF Core cho SQL Server trước khi phục vụ các endpoint Excel. Migration `AddExcelTemplates` đăng ký sáu mẫu phiên bản 1. Chạy `AuthorizationSeeder` bằng cấu hình `AuthorizationSeed:Enabled` để bổ sung quyền `IMPORT` và `EXPORT` cho ba danh mục. Seeder cấp các quyền mới cho vai trò Admin. Cấp quyền cho vai trò khác theo nhu cầu sử dụng.

Mẫu XML nằm trong `QuanLyThieuNhi.Infrastructure/Excel/Templates`. `BaseTemplate.xml` định nghĩa bố cục chung. File trong `Import` hoặc `Export` chọn cột và nội dung. Khi thay đổi mẫu, tăng phiên bản XML và cập nhật bản ghi phiên bản/hash trong migration phát hành. Nếu đổi BaseTemplate, cập nhật tất cả mẫu kế thừa. Hash là SHA-256 chữ hoa trên hai văn bản theo thứ tự BaseTemplate rồi mẫu con. Bỏ BOM, chuẩn hóa xuống dòng LF, mã hóa UTF-8 và đặt độ dài byte 4 byte big-endian trước mỗi văn bản. Triển khai migration và các instance API cùng phiên bản. Nếu SQL và XML đóng gói không khớp, API trả lỗi máy chủ.
