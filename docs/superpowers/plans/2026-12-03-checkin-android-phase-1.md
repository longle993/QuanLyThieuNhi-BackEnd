# Kế hoạch giai đoạn 1 thay backend Android CheckInApp

**Mục tiêu** Chạy thông suốt đăng nhập → chọn năm/lớp/buổi → đọc roster → quét và xác nhận điểm danh cho cả hai nhóm trên Android.

**Kiến trúc** API /api/v1 ánh xạ HTTP qua IApiRequest và MediatR. Application giữ quy tắc nghiệp vụ. Persistence triển khai port dùng AppDbContext và SQL Server. Identity xử lý xác thực. Các API đang hoạt động giữ hợp đồng riêng.

**Đặc tả** [Giai đoạn 1 Android](../specs/2026-12-03-checkin-android-phase-1-design.md)

**Công nghệ** ASP.NET Core, MediatR, FluentValidation, Identity, JWT Bearer, EF Core, SQL Server, xUnit, WebApplicationFactory và CheckInApp Android.

## Công việc theo thứ tự

### 1. Khóa hợp đồng và mốc kiểm thử

- [ ] Trích fixture JSON từ CheckInApp cho login/refresh/logout, năm học, buổi, hai roster, hai check-in. Đối chiếu từng trường app đọc trong apps/mobile/App.js. Giữ kết quả sai loại, buổi đóng, ngoài lớp, trùng và payload khác cùng khóa.
- [ ] Chốt thời hạn token, quy tắc tài khoản, đầu vào quản trị và bàn giao nguồn dữ liệu. Chốt bản Android dùng cho nghiệm thu và danh sách màn hình ngoài phạm vi sẽ ẩn.
- [ ] Ghi mốc test trên QuanLyThieuNhi. Mỗi lát cắt bên dưới viết test, chứng minh Red đúng lý do, triển khai tối thiểu, rồi chạy lại Green. Dùng SQL Server thật cho giao dịch, ràng buộc và migration.

### 2. Phiên Android và năm học

- [ ] Red HTTP cho đăng nhập active/inactive, refresh xoay vòng đồng thời, token thu hồi, logout và bảo toàn đăng nhập cookie cũ. Kiểm body tương thích và policy bearer.
- [ ] Thêm API Controllers/AndroidAuthController.cs và Controllers/AndroidCatalogController.cs, request/response trong Models/Requests/Android. Đăng ký bearer scheme riêng, khóa cấu hình server, ghi phiên và refresh token hash, cấp/revoke qua Identity. Giữ cookie endpoint hiện có.
- [ ] Thêm truy vấn năm học theo quyền và ánh xạ startDate/endDate. Seed quyền mới, test 401/403 và thử restore phiên trên app.

### 3. Buổi, phân công và roster

- [ ] Red cho nhiều buổi/ngày, thời điểm mở/đóng, khác năm/lớp, snapshot cả hai nhóm, roster sau khi sửa ghi danh và phản hồi ngoài phạm vi.
- [ ] Tạo entity BuoiDiemDanh, PhanCongGiaoLyVien và danh sách dự kiến. Tạo cấu hình EF, migration và service. Triển khai use case quản trị tạo/hủy buổi, đồng bộ roster trước giờ và quản lý phân công. Ưu tiên lát cắt quản trị API để có dữ liệu thử.
- [ ] Thêm Queries/AttendanceSessions và API Controllers/AndroidAttendanceController.cs để đọc buổi/roster. Dùng TimeProvider cho biên giờ. Kiểm truy vấn projection, không N+1 và đúng quyền lớp.

### 4. Check-in và tương thích thẻ

- [ ] Red API/SQL cho thẻ hai loại, sai loại, sai lớp, đã thu hồi, nhóm tắt và buổi hủy. Kiểm hai request đồng thời, retry sau khi buổi đóng, conflict payload và rollback receipt/audit.
- [ ] Thêm Commands/AttendanceCheckIn, port nhận diện mã và Persistence service. Dùng lại PersonQrCode và dữ liệu credential đã ánh xạ. Tạo unique index cho attendance/receipt, phối hợp khóa buổi để tránh xung đột khi hủy buổi và quét.
- [ ] Ánh xạ payload và response đúng route cho cả hai nhóm. Android cập nhật kiểm tra mã cục bộ và cấu hình URL trong repo CheckInApp. Kiểm login, refresh, quét camera, nhập mã và tải lại roster.

### 5. Đối soát và nghiệm thu

- [ ] Kiểm migrate trên DB sạch và DB đang có Excel/LichDiemDanh. Chạy nhập thử dữ liệu mẫu cũ trên bản sao, ghi tổng số, dangling refs, mã trùng và hồ sơ ngoài phạm vi.
- [ ] Chạy xUnit, test HTTP, kiểm tra EF snapshot, và nghiệm thu Android bằng thẻ thiếu nhi và giáo lý viên. Đối chiếu spec với diff và checklist. Ghi rõ phần dữ liệu cũ hoặc thiết bị chưa có bằng chứng.

## Điểm rà spec và plan

| Hành vi | Nhiệm vụ kiểm chứng |
| --- | --- |
| Phiên Android và hợp đồng API | 1, 2 |
| Buổi và roster theo lớp/năm và quyền | 3 |
| QR hai nhóm, ghi một lần và rollback | 4 |
| Migrate, Android và dữ liệu thẻ đã in | 5 |

Không có bước viết mã trong lượt lập kế hoạch. Đã chốt tài khoản kích hoạt trên QuanLyThieuNhi và yêu cầu đăng nhập lại. Cập nhật Android được phép. Giữ thẻ cũ là điều kiện nghiệm thu, cần chạy chuyển hash và xác nhận trên thiết bị trước cắt chuyển. Không chuyển mật khẩu hoặc phiên cũ. Chốt fixture, chạy Red và khóa từng lát cắt trước khi viết mã doanh nghiệp.

## Bàn giao giữa các agent

- Reviewer đối chiếu hợp đồng và các nhánh quyền, thẻ cũ, tính nhất quán giao dịch.
- Test sở hữu fixture và assertion, chạy Red rồi khóa từng lát cắt trước khi Senior đổi mã nghiệp vụ tương ứng.
- Senior phụ trách backend, Android và công cụ chuyển credential. Giữ thay đổi hai repo trên hai nhánh cục bộ đến khi nghiệm thu.
- Baseline backend 50/50 kiểm thử Release với SQL Server LocalDB.

## Trạng thái bàn giao

- [x] Chốt đặc tả, chia lát cắt và khóa Red cho xác thực, điểm danh, quyền, thẻ cũ và nâng cấp migration.
- [x] Triển khai backend, thay đổi source Android và công cụ chuyển hash thẻ.
- [x] Review các lát cắt và kiểm lại diff sau các bản sửa cuối.
- [x] Kiểm tra 61 test Release với SQL Server LocalDB, schema EF và bundle Android.
- [ ] Đối soát ID trên bản sao DB nghiệp vụ và chạy thử công cụ với dữ liệu hash thật.
- [ ] Nghiệm thu đăng nhập, làm mới phiên và quét thẻ đã in của cả hai nhóm trên thiết bị Android trước khi cắt chuyển.
