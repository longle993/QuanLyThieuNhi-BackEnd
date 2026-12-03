# Đặc tả giai đoạn 1 thay backend Android CheckInApp

## Phạm vi và quyết định thiết kế

Android đăng nhập, khôi phục phiên, chọn năm học và buổi theo lớp, xem danh sách thiếu nhi và giáo lý viên, quét hoặc nhập mã thẻ vào màn điểm danh và thấy kết quả ghi nhận. Thêm API tương thích /api/v1 trong QuanLyThieuNhi. Dùng lại Identity, NamHoc, Lop, ThieuNhi, GiaoLyVien, GhiDanh và QR hiện có. Giữ hợp đồng cookie /api/Auth/login và các API quản trị hiện tại.

Dùng tài khoản đã kích hoạt trên backend mới. Lần cắt chuyển yêu cầu đăng nhập lại. Tính năng tự đăng ký và duyệt trên Android, quản lý dashboard/logo/avatar, báo cáo, lịch lặp và sửa điểm danh thuộc giai đoạn sau. Bản Android giai đoạn 1 cần cấu hình URL tương thích và ẩn các chức năng ngoài phạm vi để không tạo lời gọi lỗi.

Bắt buộc giữ thẻ đã in khi chuyển dữ liệu: nhập hash của credential chưa thu hồi cùng loại hồ sơ và ID đã ánh xạ. Không chuyển raw token. Kiểm tra hai loại thẻ trên thiết bị. Android hiện chặn theo tiền tố CG1- trước khi gọi API, nên build Android giai đoạn 1 cần hỗ trợ mã QR do QuanLyThieuNhi cấp hoặc ưu tiên phát hành định dạng tương thích có định tuyến rõ loại. Cập nhật Android để chấp nhận cả hai định dạng, server xác nhận loại theo route. Trang điểm danh không được yêu cầu người dùng đổi thẻ. Tác vụ chuyển credential dùng công cụ chạy riêng trên bản sao dữ liệu nghiệp vụ, nhận ánh xạ ID từng loại, lưu SHA-256 chữ hoa của UTF-8 mã đã Trim nhưng giữ nguyên hoa thường của mã gốc, như nguồn và đối soát đã nhập, đã thu hồi, thiếu ánh xạ hoặc xung đột. Cấm chuyển lưu raw token. Hai nhánh phát hành phối hợp, chưa cắt chuyển nếu chưa thử thẻ thật của cả hai nhóm.

## Hợp đồng Android

Mọi route bên dưới có tiền tố /api/v1. Thành công trả JSON camelCase trực tiếp như CheckInApp. Lỗi trả title/message và code để app hiện đúng thông báo. Binding không hợp lệ 400, chưa xác thực 401, thiếu quyền hoặc ngoài phạm vi lớp 403, thiếu tài nguyên 404, xung đột nghiệp vụ 409. Dùng status và shape thực tế của source cũ làm mốc, bao gồm trường hợp cả hai lần quét hợp lệ trả 200.

| Route | Đầu vào và đầu ra |
| --- | --- |
| POST /auth/login | email, password, client=mobile. Trả accessToken, refreshToken, expiresAtUtc và user với id, email, fullName, saintName, permissions luôn là chuỗi số thập phân, quyền quét ánh xạ bit 11. |
| POST /auth/refresh | refreshToken, client=mobile. Cấp cặp token mới một lần, lưu hash refresh token. |
| POST /auth/logout | Bearer hiện hành. Thu hồi phiên và trả 204. |
| GET /catalog/years | Trả items với id, name, startDate, endDate, isActive theo phạm vi người gọi. |
| GET /attendance-sessions | from, until, yearId, classId tùy chọn. Trả items với id, classRoomId, className, date, opensAtUtc, closesAtUtc, studentAttendanceEnabled, catechistAttendanceEnabled, cancelled, status và số liệu buổi. |
| GET /attendance-sessions/{id}/roster | Trả session và items với studentId, code, tên, hiện diện, recordId, recordedAtUtc, checkedOutAtUtc và version theo hợp đồng cũ. |
| GET /attendance-sessions/{id}/catechists | Trả items với id, tên và record nullable có checkedInAtUtc. |
| POST /attendance-sessions/{id}/students/check-ins | credential, clientRequestId, method. Route chọn loại. |
| POST /attendance-sessions/{id}/catechists/check-ins | Cùng hợp đồng, yêu cầu thêm quyền điểm danh GLV. |

Check-in response dùng resultCode Created/AlreadyCheckedIn, attendanceRecordId, studentId, studentName, studentCode, present, recordedAtUtc, version và personType Student/Catechist. Giữ tên studentId/studentName cho cả GLV để Android đọc đúng. Các trường tương thích ít dùng phải được xác nhận bằng fixture từ source cũ trước khi viết DTO.

## Mô hình và quy tắc nghiệp vụ

- BuoiDiemDanh gắn Lop và NamHoc, lưu ngày địa phương và cửa sổ UTC, hai cờ nhóm, trạng thái hủy và version. Một lớp có thể có nhiều buổi/ngày. Dùng API quản trị tạo/hủy buổi đơn lẻ và quản lý phân công có hiệu lực theo ngày. LichDiemDanh hiện hữu đứng riêng trong giai đoạn này. Không sinh tự động buổi từ lịch toàn cục.
- Khi tạo buổi, lưu danh sách dự kiến của từng nhóm từ ghi danh năm học và phân công giáo lý viên có hiệu lực. Chỉ cho đồng bộ danh sách một cách tường minh trước khi mở và trước khi có bản ghi điểm danh. Giữ roster sau khi mở, gồm ID và dữ liệu hiển thị để các thay đổi danh mục sau đó không làm sai lịch sử. Excel Replace phải tiếp tục lưu được hồ sơ/lớp với cùng ID và không làm mất roster cũ. Khoảng hiệu lực theo [từ ngày, đến ngày). Kiểm tra lớp thuộc năm, ngày nằm trong năm học, giờ mở trước đóng và không tạo trùng cùng lớp/khung giờ. Múi giờ nghiệp vụ Asia/Ho_Chi_Minh.
- Quyền mới cấp qua permission hiện có. Năm và danh sách buổi lọc theo lớp quản trị hoặc được phân công. Đọc roster và quét đều kiểm tra phạm vi lớp tại server. Quét GLV cần quyền riêng ngoài quyền CheckIn. API quản trị buổi và phân công dùng policy riêng. Tài khoản bị khóa hoặc phiên đã thu hồi không sử dụng API mới.
- Check-in kiểm tra buổi mở theo [mở, đóng), chưa hủy, nhóm đang bật, mã hợp lệ, còn hiệu lực và đúng loại, người có trong roster. Giữ QR và Barcode Android đang gửi. Nếu hỗ trợ method Manual từ API, yêu cầu quyền sửa điểm danh tương ứng. Mã cũ có thể ánh xạ theo hash và được kiểm tra thu hồi.
- Một bản ghi duy nhất theo (buổi, loại, hồ sơ). Khóa gửi lại theo (actor, clientRequestId) kèm hash của buổi, loại, credential và method. Cùng khóa/cùng payload trả kết quả cũ, kể cả sau khi buổi đóng nếu caller vẫn có quyền. Cùng khóa khác payload trả 409. Quét lại với khóa mới trả AlreadyCheckedIn và giữ thời điểm ghi đầu tiên. Attendance, biên nhận và audit của lần tạo phải commit cùng giao dịch.
- Idempotency check-in lưu riêng với receipt Excel. Dùng SQL Server unique constraint, transaction và kiểm thử song song. Trường có UpdatedAt được cập nhật UTC khi ghi hợp lệ. Replay biên nhận trả kết quả đã lưu và không ghi mới.

## Tiêu chí nghiệm thu

1. Android đăng nhập bằng email, refresh sau 401 và đăng xuất. Phiên hết hạn, bị thu hồi, replay refresh và tài khoản bất hoạt bị từ chối. Endpoint cookie cũ chạy như trước.
2. Danh sách buổi đúng lớp/năm/ngày, trạng thái đúng biên giờ và hỗ trợ nhiều buổi/ngày. Hai roster hiển thị đúng người và bản ghi mới sau quét.
3. Cả hai loại thẻ quét thành công trên Android. Sai loại, sai lớp, mã thu hồi, nhóm tắt, giờ đóng/hủy và thiếu quyền đều trả đúng lỗi, không ghi DB.
4. Retry sau lỗi mạng, quét trùng và hai request đồng thời không phát sinh bản ghi trùng. Dữ liệu roster cũ còn nguyên khi danh mục thay đổi.
5. Migration chạy được trên DB thử nghiệm sạch và từ phiên bản hiện tại. Quy trình nhập tài khoản/lớp/ghi danh/phân công và mã nguồn cũ có báo cáo đối soát. Thiếu dữ liệu thẻ cũ được ghi là điều kiện triển khai, không được tính là đã kiểm chứng.

## Chi tiết từ review hợp đồng

- Tài khoản dùng Identity hiện hành, phải tồn tại, có mật khẩu, được quản trị viên bật cho Android và không bị khóa theo cấu hình tài khoản. Chính sách phiên Android kiểm lại tài khoản, trạng thái phiên và quyền khi phục vụ yêu cầu. Admin hoạt động có phạm vi toàn cục; người khác chỉ đọc/quét lớp có phân công hợp lệ và quyền tương ứng. Các quyền người dùng lấy từ permission hiện hành.
- Android gọi cả hai roster khi mở buổi. Cả hai dùng quyền xem buổi; quyền điểm danh GLV áp dụng khi ghi GLV. Chỉ đăng xuất tự động nếu refresh phiên thất bại, không đăng xuất vì request nghiệp vụ sau refresh trả lỗi.
- Quản trị dùng POST /api/v1/admin/attendance-sessions để tạo buổi, POST /{id}/cancel và /{id}/sync-roster để hủy và đồng bộ. Dùng POST /api/v1/admin/catechist-assignments để phân công và DELETE /{id} để kết thúc theo quy tắc. Endpoint trả 201 có URL đọc bản ghi thực tế hoặc thống nhất 200 với client gọi quản trị.
