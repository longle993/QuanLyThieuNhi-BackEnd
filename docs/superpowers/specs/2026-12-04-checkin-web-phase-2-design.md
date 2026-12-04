# Đặc tả giai đoạn 2 Web vận hành điểm danh

## Mục tiêu

Trên Web, người quản trị chuẩn bị lịch tuần và ngoại lệ cho lớp, phân công giáo lý viên, chuyển lớp có ngày hiệu lực và chỉnh điểm danh có lý do. Giai đoạn 2 xây trên hai nhánh giai đoạn 1. Android tiếp tục dùng /api/v1, quét QR mới và thẻ cũ. Báo cáo tổng hợp thuộc giai đoạn sau.

## Web và HTTP

Tạo màn hình riêng /checkin-ops trong CheckInApp. Các màn hình CheckInApp cũ vẫn dùng hợp đồng hiện hành. Trang mới dùng cùng origin với API qua Vite proxy lúc phát triển hoặc reverse proxy lúc chạy. Dùng cookie ASP.NET Core Identity, riêng với bearer Android. Với mọi POST/PUT, kể cả đăng nhập và đăng xuất, bắt buộc token chống giả mạo request. GET trả dữ liệu chỉ đọc. Quyền thao tác và phạm vi được kiểm ở backend. DTO ứng dụng là JSON camelCase. Lớp tương thích cho Web dùng trực tiếp hợp đồng bên dưới, trên tiền tố /api/checkin-ops.

| Route | Hành vi |
| --- | --- |
| GET /auth/csrf, POST /auth/login, GET /auth/me, POST /auth/logout | Antiforgery, cookie, danh sách quyền và tên người dùng. Đăng nhập bằng email tài khoản Identity đã bật và có quyền truy cập Web. |
| GET /catalog?yearId&classId&onDate | Trả các năm/lớp và người phù hợp cho bộ chọn; giáo lý viên dùng trong phân công. |
| GET /schedules?yearId&classId | Lịch tuần của lớp. |
| POST /schedules, PUT /schedules/{id} | Tạo/sửa lịch tuần gồm yearId, classId, dayOfWeek, fromDate, untilDate (nullable, mốc kết thúc không bao gồm), opensAt, closesAt, hai cờ nhóm. PUT nhận version. |
| PUT /schedules/{id}/exceptions/{date} | Hủy hoặc đổi giờ/cờ nhóm cho ngày cụ thể. |
| POST /sessions/generate | yearId, classId, fromDate, untilDate (bao gồm cả hai, tối đa 31 ngày). Tạo và đối chiếu các buổi từ lịch và ngoại lệ. |
| GET /sessions?yearId&classId&fromDate&untilDate, GET /sessions/{id}/roster | Buổi theo lớp và roster cả hai nhóm kèm record/version. |
| GET /assignments?yearId&classId, POST /assignments, PUT /assignments/{id} | Phân công một giáo lý viên trong khoảng hiệu lực. Sửa/kết thúc không xóa lịch sử đã qua. |
| POST /transfers | yearId, studentId, sourceClassId, targetClassId, effectiveDate. Yêu cầu phạm vi trên cả hai lớp. |
| PUT /sessions/{id}/corrections/{personType}/{personId} | present, checkedInAtUtc, checkedOutAtUtc, expectedVersion nullable, reason. Trả record mới nhất. |
| GET /sessions/{id}/corrections | Đọc lịch sử sửa có actor, UTC timestamp, lý do, giá trị trước/sau. |

Thiếu quyền 403, phiên thiếu/hết hạn 401, input sai 400, ID không có 404, phiên bản cũ/trùng/xung đột 409. API ghi trả 200 với DTO kết quả. Dùng các quyền View/Create/Update và quyền mới CORRECT, TRANSFER riêng. Quyền tài nguyên trên Controller đi cùng kiểm tra phạm vi năm/lớp trong handler. Giữ 401/403 dạng API, kể cả cookie chưa có. Token chống CSRF lấy lại khi đổi trạng thái đăng nhập.

## Nghiệp vụ

- **Lịch:** Một lớp có nhiều khung cùng ngày, các khoảng hiệu lực/giờ cùng lớp và thứ không chồng lấn. Giờ Việt Nam chuyển sang UTC, mở trước đóng. Ngoại lệ chỉ áp cho ngày khớp lịch. Buổi tự sinh có danh tính duy nhất theo ID lịch và ngày địa phương. Đổi giờ giữ ID. Nếu đã có buổi thủ công cùng khung thì báo xung đột. Hủy theo ngoại lệ giữ lại buổi đã sinh cùng ID. Lịch thay đổi chỉ tác động buổi tương lai chưa mở, chưa ghi điểm danh. Giữ buổi đã mở và snapshot. Lệnh generate idempotent, chạy trong SQL transaction và phối hợp khóa với thao tác hủy, quét và chỉnh. Có thể chạy từ trang Web trước khi tới ngày. Worker tùy cấu hình chạy ngay khi khởi động rồi mỗi 10 phút. Worker dùng cùng ca sử dụng dưới tài khoản quản trị hoạt động có quyền tạo và đọc lịch. Mỗi lượt kiểm tra tối đa 31 ngày, mặc định 14 ngày, trong phạm vi năm học.
- **Phân công:** Khoảng [từ ngày, đến ngày), không chồng lấn cho cùng người/lớp. Dùng cho quyền và roster ở đúng ngày buổi. Giữ snapshot của buổi đã mở.
- **Chuyển lớp:** Một nguồn lịch sử theo (thiếu nhi, năm học) trong luồng vận hành. Khi chuyển lần đầu, dùng ghi danh hiện tại làm mốc nếu chưa có lịch sử, cắt khoảng lớp nguồn tại ngày hiệu lực rồi mở khoảng lớp đích. Các lớp cùng năm học, ngày hiệu lực hợp lệ, không thay lịch sử đã qua hoặc buổi đã mở. Không có lịch sử thì dùng GhiDanh. Khi đã quản lý bằng chuyển lớp, luồng vận hành/roster đọc lịch sử theo ngày, không suy từ giá trị GhiDanh hiện tại. Giữ API GhiDanh giai đoạn 1 phục vụ CRUD danh mục; hợp nhất luồng chỉnh danh mục trực tiếp và báo cáo lịch sử sẽ là phần tiếp theo. Không thêm FK làm chặn Excel Replace. Roster sinh mới và đồng bộ đọc cùng resolver theo ngày.
- **Chỉnh:** Chỉ trong roster, nhóm đang bật và buổi đã mở, chưa hủy. Vắng mặt có thể ghi mới với expectedVersion rỗng. Có mặt cần giờ vào, giờ ra nếu có không trước giờ vào. Phiên bản phải khớp với bản ghi đang có. Lý do bắt buộc. Ghi audit append-only trong cùng transaction với bản ghi và cập nhật UTC/version. Receipt check-in cũ giữ nguyên trong replay. Quét mới và scan receipt không được đổi kết quả chỉnh ngoài quy tắc hiện có.

## Nghiệm thu

Từ Web đăng nhập, lên lịch hai khung một ngày, sinh lại không trùng, thay một buổi tương lai và hủy một buổi. Phân công và chuyển lớp đúng ngày hiệu lực. Android thấy dữ liệu mới qua API giai đoạn 1. Web sửa trạng thái hoặc giờ, xem audit và cả hai người cùng thao tác không mất cập nhật. Xác nhận phạm vi, antiforgery và các bất biến qua HTTP/SQL trên DB tạm được bảo vệ.

## Chi tiết chốt trước Red

- Quét khóa mới sau khi sửa thành vắng trả AlreadyCheckedIn với present=false và giữ bản ghi đã chỉnh. Replay khóa cũ trả đúng biên nhận cũ. Roster và số liệu Android dùng cờ hiện diện thay vì suy từ sự tồn tại của record.
- PUT phân công cho phép sửa khoảng tương lai hoặc kết thúc từ ngày hiện tại trở đi mà giữ nguyên phần lịch sử. Không sửa fromDate của phân công đã bắt đầu. Chỉnh điểm danh kiểm quyền lớp theo ngày buổi như luồng giai đoạn 1.
- Dùng DateTimeOffset/RFC 3339 ở API, formatter Web giữ offset có sẵn. Proxy đúng namespace API mới. Web hiển thị lỗi 409 và tải lại phiên bản hiện hành trước khi người dùng quyết định gửi lại.
