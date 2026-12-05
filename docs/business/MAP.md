# Bản đồ nghiệp vụ QuanLyThieuNhi

QuanLyThieuNhi quản lý hồ sơ, tổ chức lớp và ghi nhận chuyên cần. Web CheckInApp phục vụ vận hành và báo cáo. Android phục vụ điểm danh tại chỗ. Cả hai lấy dữ liệu buổi và ghi nhận điểm danh từ QuanLyThieuNhi.

[Mở kế hoạch chuyển đổi và nghiệm thu](PLAN.md)

| Nhu cầu | Mô-đun | Dữ liệu liên quan |
| --- | --- | --- |
| Đăng nhập, cấp quyền, liên kết giáo lý viên | [Tài khoản và phân quyền](modules/01-tai-khoan.md) | Tài khoản, vai trò, giáo lý viên, phân công |
| Tạo năm, lớp, hồ sơ và chuyển lớp | [Danh mục và hồ sơ](modules/02-danh-muc.md) | Năm học, lớp, thiếu nhi, giáo lý viên, ghi danh |
| Tải mẫu, nhập hoặc xuất danh mục | [Excel danh mục](modules/03-excel.md) | Template, phiên bản, khóa nhận diện, kết quả nhập |
| Lập lịch, tạo hoặc hủy buổi | [Lịch và buổi điểm danh](modules/04-lich-buoi.md) | Lịch, ngoại lệ, buổi, danh sách theo buổi |
| Quét hoặc in thẻ, xem và chỉnh điểm danh | [Điểm danh và QR](modules/05-diem-danh-qr.md) | QR, danh sách buổi, lượt vào và ra, nhật ký |
| Xem chuyên cần, đi muộn, về sớm và lịch sử | [Báo cáo](modules/06-bao-cao.md) | Buổi đã kết thúc, danh sách buổi, điểm danh |
| Lưu bố cục, cập nhật tên và logo | [Thiết lập Web](modules/07-thiet-lap-web.md) | Bố cục cá nhân, nhận diện chung, ảnh hồ sơ |

## Luồng vận hành

1. Quản trị viên kích hoạt tài khoản và cấp quyền. Giáo lý viên cần liên kết hồ sơ và được phân công để thao tác trong lớp tương ứng.
2. Người quản lý chuẩn bị năm học, lớp, hồ sơ và ghi danh. Khi nhập theo lô, tải mẫu mới nhất của đúng danh mục.
3. Người quản lý thiết lập lịch và ngoại lệ, sinh buổi, rồi kiểm tra danh sách của từng buổi.
4. Người điểm danh chọn buổi và đối tượng. QR được đối chiếu với danh sách buổi. Người có quyền có thể chỉnh lượt và ghi lý do.
5. Người phụ trách xem báo cáo sau khi buổi kết thúc. Khi số liệu lệch kỳ vọng, đối chiếu lịch sử cá nhân, danh sách của buổi và nhật ký chỉnh.

## Cách tra cứu

Bắt đầu bằng dòng tương ứng trong bảng, sau đó theo liên kết giữa các mô-đun nếu thay đổi ảnh hưởng dữ liệu dùng chung. Ví dụ, thay đổi ngày chuyển lớp ảnh hưởng danh sách buổi và báo cáo. Thay đổi trường trong mẫu Excel ảnh hưởng cả việc tải mẫu mới và xử lý file cũ.

Graphify hỗ trợ đối chiếu cấu trúc source giữa hai repo. Quy tắc nghiệp vụ trong các mô-đun được đối chiếu với triển khai và các kịch bản nghiệm thu. Xem [phạm vi và kết quả Graphify](../references/graphify.md).
