# Vận hành điểm danh Web giai đoạn 2

## Cài đặt môi trường

Triển khai cùng mã Android giai đoạn 1 và áp migration AddCheckInOperations trên bản sao DB trước. Chạy AuthorizationSeeder để đăng ký quyền Web. Quản trị viên cấu hình tài khoản Identity có email đã xác nhận cùng các quyền cần thiết. Quyền đọc Web là BUOI_DIEM_DANH:MANAGE_VIEW. Tạo lịch và sinh buổi cần CREATE, sửa lịch và ngoại lệ cần UPDATE, còn chỉnh điểm danh cần CORRECT. Phân công và chuyển lớp yêu cầu quyền riêng của danh mục. Ngoài quyền hành động, backend kiểm tra phạm vi lớp theo ngày hiệu lực.

Phục vụ frontend /checkin-ops và API /api/checkin-ops trên cùng origin. Với Vite, CHECKIN_OPS_API_URL trỏ về QuanLyThieuNhi. Với reverse proxy, định tuyến namespace API trên sang QuanLyThieuNhi và phục vụ trang qua SPA fallback. Web dùng cookie Identity và header X-CSRF-TOKEN lấy từ /api/checkin-ops/auth/csrf. Dùng HTTPS tại môi trường triển khai.

## Route theo controller

CheckInApp Web gọi cả các URL `/api/checkin-ops` và URL của các controller theo nghiệp vụ. Định tuyến các prefix Web sử dụng sang QuanLyThieuNhi qua reverse proxy.

| Nghiệp vụ | Route |
| --- | --- |
| Lịch tuần và ngoại lệ | `/api/LichDiemDanh/weekly`, `/api/LichDiemDanh/weekly/{id}/exceptions/{date}` |
| Chuyển lớp theo ngày hiệu lực | `POST /api/GhiDanh/transfers` |
| Quét thiếu nhi hoặc giáo lý viên | `POST /api/ThieuNhi/sessions/{id}/check-ins`, `POST /api/GiaoLyVien/sessions/{id}/check-ins` |
| In hoặc cấp QR theo danh sách buổi | `GET /api/Qr/sessions/{id}/cards/{personType}/{personId}`, `POST` cùng URL để cấp |
| Sinh buổi, danh sách, chỉnh điểm danh và ảnh theo buổi | `/api/DiemDanh/sessions` và các route con |
| Chuyên cần, lịch sử và giờ điểm danh | `/api/BaoCaoDiemDanh/attendance`, `/api/BaoCaoDiemDanh/history`, `/api/BaoCaoDiemDanh/timing` |
| Danh mục theo phạm vi vận hành | `/api/NamHoc/attendance`, `/api/Lop/attendance`, `/api/ThieuNhi/attendance`, `/api/GiaoLyVien/attendance` |
| Bố cục tổng quan theo tài khoản | `GET /api/Dashboard/layout`, `PUT /api/Dashboard/layout` |

CheckInApp Web dùng `/api/ThieuNhi` và `/api/GiaoLyVien` cho CRUD hồ sơ và Excel. Định tuyến cả hai prefix tới QuanLyThieuNhi trên cùng origin. Danh sách thiếu nhi nhận `yearId` và `classId`, còn Excel thiếu nhi dùng `namHocId` và `lopId` khi cần lọc lớp lúc xuất. Tạo, sửa, xóa hồ sơ và kiểm tra hoặc thực hiện nhập Excel đều yêu cầu CSRF. Xóa hàng loạt vẫn có các URL tương thích riêng.

Danh mục lớp và bộ chọn lớp trong màn thiếu nhi dùng `GET /api/Lop?namHocId=...` và đọc `ApiResult.data`. CRUD và Excel lớp dùng `/api/Lop`. Gửi `namHocId` khi kiểm tra tệp, nhập hoặc xuất. CRUD ghi và hai POST nhập yêu cầu CSRF. Xem trước xóa và xóa hàng loạt vẫn dùng các route con dưới `/api/checkin-ops/catalog-admin/classes`.

CRUD năm học dùng `/api/NamHoc`, đọc danh sách từ `ApiResult.data` và gửi CSRF khi tạo, sửa hoặc xóa. Xem trước và xóa hàng loạt dùng `POST /api/NamHoc/bulk/preview` và `POST /api/NamHoc/bulk/delete`, gửi `{ ids }` cùng CSRF ở cả hai bước. Bộ chọn năm học theo phạm vi điểm danh dùng `/api/NamHoc/attendance`.

CheckInApp Web ghép danh mục theo phạm vi từ bốn controller; chỉ tải danh sách người khi đã chọn năm học và lớp. Triển khai Web cùng backend và định tuyến thêm `/api/NamHoc`, `/api/Lop`, `/api/ThieuNhi`, `/api/GiaoLyVien` và `/api/Dashboard` cho các đường gọi này.

## Tự sinh buổi theo lịch

Đặt CheckInSchedule__Enabled=true để bật worker. Cấu hình CheckInSchedule__ActorId bằng ID của tài khoản quản trị đã kích hoạt, có MANAGE_VIEW và CREATE. CheckInSchedule__DaysAhead mặc định 14, hợp lệ từ 1 đến 31. Worker chạy lúc khởi động rồi mỗi 10 phút. Cả worker và nút Sinh buổi dùng cùng ca sử dụng. Nếu có khung giờ xung đột, log ghi lớp và mã lỗi để người phụ trách xử lý trước lần chạy kế tiếp.

## Quy trình thực tế

1. Chọn năm, lớp, lịch tuần và khung giờ. Cùng một ngày có thể có nhiều khung rời nhau.
2. Thêm ngoại lệ hủy hoặc đổi giờ cho ngày cụ thể. Chọn khoảng ngày và sinh các buổi chuẩn bị. Lần sinh lại đối chiếu theo định danh lịch và ngày, giữ nguyên buổi đã mở.
3. Phân công giáo lý viên hoặc chuyển lớp có ngày hiệu lực. Chạy Sinh buổi theo lịch lại cho các buổi tương lai đã tạo để cập nhật roster. Danh sách của buổi đã mở được giữ lại.
4. Mở buổi để chọn thiếu nhi hoặc giáo lý viên cần sửa trạng thái/giờ. Nhập lý do, lưu và kiểm tra nhật ký trước/sau. Khi có 409, mở lại bản ghi hiện tại trước khi quyết định gửi lại.

## Dữ liệu và quay lui

Đối soát migration với bản sao có các buổi và điểm danh giai đoạn 1. Trước khi triển khai, sao lưu theo quy trình đang dùng. Nếu cần quay lui schema, ưu tiên khôi phục bản sao lưu bằng quy trình vận hành. Ở giai đoạn 2 một buổi hủy và một buổi hoạt động có thể cùng cửa sổ giờ, trong khi unique index cũ không cho phép điều này. Down migration trên dữ liệu đã vận hành có thể dừng vì xung đột. Giải quyết theo chính sách lưu lịch sử trước khi đổi schema.

Ghi danh hiện tại tiếp tục phục vụ API danh mục. Roster vận hành đọc lịch sử chuyển lớp theo ngày nếu đã có, rồi dùng GhiDanh khi chưa có. Khi đối chiếu dữ liệu, so theo ngày buổi và xác nhận Android thấy roster cập nhật.
