# CheckInApp Android giai đoạn 1

## Chuẩn bị môi trường thử nghiệm

Áp dụng hai migration EF `AddAndroidAuthSessions` và `AddAndroidAttendance` vào bản sao SQL Server. Chạy seeder quyền với `AuthorizationSeed__Enabled=true`. Cấu hình `AndroidAuth__SigningKey` bằng secret ít nhất 32 byte. Issuer và Audience có thể cấu hình bằng `AndroidAuth__Issuer` và `AndroidAuth__Audience`.

Android yêu cầu tài khoản QuanLyThieuNhi có email. Quản trị viên có thể dùng phiên cookie hiện tại và gọi `PUT /api/v1/admin/android-accounts/{id}/activation` với body `{ "enabled": true }`. Tắt kích hoạt sẽ thu hồi các phiên Android. Luồng cookie vẫn dùng cơ chế Identity hiện có. Đăng nhập lại trong bản Android mới.

Cấp `BUOI_DIEM_DANH:VIEW` để đọc năm, buổi và roster. Cấp thêm `BUOI_DIEM_DANH:CHECK_IN` để điểm danh và `BUOI_DIEM_DANH:CHECK_IN_CATECHIST` để quét thẻ giáo lý viên. Người dùng thường cần tài khoản liên kết với giáo lý viên được phân công của lớp. Người quản trị đang hoạt động có phạm vi toàn danh mục. Các quyền tạo, cập nhật và mở mục quản trị được cấp riêng.

Tạo phân công bằng `POST /api/v1/admin/catechist-assignments` với `yearId`, `classId`, `catechistId`, `fromDate` và `untilDate` tùy chọn. Tạo buổi bằng `POST /api/v1/admin/attendance-sessions` với `yearId`, `classId`, `date`, `opensAtUtc`, `closesAtUtc`, `studentAttendanceEnabled` và `catechistAttendanceEnabled`. Ngày theo giờ Việt Nam. Roster được chụp lúc tạo buổi. Có thể đồng bộ bằng `POST /api/v1/admin/attendance-sessions/{id}/sync-roster` trước giờ mở hoặc hủy bằng `POST /api/v1/admin/attendance-sessions/{id}/cancel`.

Nếu dữ liệu nguồn chưa cung cấp mã hiển thị học sinh, API dùng ID QuanLyThieuNhi làm mã. Mã hiển thị giáo lý viên dùng dạng `GLV-XXXXXXXX`. Mã thẻ thực tế được xác thực riêng.

## Chuyển mã thẻ đã in

Từ bản sao dữ liệu CheckInApp, trích `Credentials.StudentId` hoặc `CatechistCredentials.CatechistId`, `TokenHash` và `RevokedAtUtc`. Đối soát bảng ánh xạ từng loại hồ sơ sang ID QuanLyThieuNhi trước khi nhập. Chỉ đưa chuỗi SHA-256 64 ký tự hex vào tệp, giữ nguyên hash do hệ thống cũ phát hành.

```json
{
  "credentials": [
    {
      "personType": "Student",
      "sourcePersonId": "11111111-1111-1111-1111-111111111111",
      "tokenHash": "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA",
      "revokedAtUtc": null
    }
  ],
  "mappings": [
    {
      "personType": "Student",
      "sourcePersonId": "11111111-1111-1111-1111-111111111111",
      "targetPersonId": "22222222-2222-2222-2222-222222222222"
    }
  ]
}
```

Dùng `personType` là `Student` hoặc `Catechist`. Đặt kết nối của bản sao đích đã được migrate vào biến `CHECKIN_IMPORT_SQL_CONNECTION`. Chạy kiểm tra rồi mới áp dụng trên bản sao:

```powershell
dotnet run --project tools/LegacyCheckInImporter -- --dry-run .\credentials.json
dotnet run --project tools/LegacyCheckInImporter -- --apply .\credentials.json
```

Báo cáo có số nhập, đã thu hồi, thiếu ánh xạ, xung đột và đã nhập trước đó. Exit code 3 nghĩa là có mục thiếu ánh xạ hoặc xung đột cần xử lý, kể cả khi các mục hợp lệ đã được ghi ở chế độ áp dụng. Chạy lại để xác nhận các mục đã xử lý. Một bản ghi thu hồi đúng loại và hash sẽ thu hồi alias đã nhập. Trước khi cắt chuyển, kiểm tra mã in thực tế của cả hai nhóm, kiểm tra thẻ thu hồi và xác nhận ghi nhận xuất hiện trong roster.

## Android

Đặt `EXPO_PUBLIC_API_URL` trỏ vào API QuanLyThieuNhi và kết thúc bằng `/api/v1`. HTTPS dùng cho thiết bị ngoài máy chủ phát triển. Android emulator phát triển dùng `http://10.0.2.2:5020/api/v1` nếu không đặt biến. Bản LAN preview nội bộ dùng cấu hình endpoint tương ứng. Chức năng đăng ký, dashboard phụ, ảnh hồ sơ và cấu hình thương hiệu chưa được dùng trong giai đoạn này.
