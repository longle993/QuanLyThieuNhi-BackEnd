# Kế hoạch dọn mã nguồn sau khi dựng Graphify

Theo [spec](../specs/2026-12-06-don-ma-nguon-sau-graphify.md).

1. Dựng Graphify, rà ứng viên bỏ hoặc gộp, ghi nhận quyết định đối với API demo. Đối chiếu tham chiếu và cơ chế gọi động.
2. Chạy đỏ với ca HTTP xác nhận API demo đã gỡ và ca kiến trúc cho các bản sao helper. Sửa nhỏ theo từng nhóm và giữ các test hành vi hiện có.
3. Build Release, chạy toàn bộ test LocalDB, chạy test Web, review độc lập và dựng lại Graphify từ code sau sửa.

Bản đầu có 270 file C#, 2.879 nút và 11.201 cạnh. Sáu ca mới đỏ đúng mục tiêu. API mẫu vẫn trả `200`, lớp rỗng còn trong assembly và bốn bản sao helper vẫn tồn tại.

Quét tương đồng phát hiện thêm các action xóa hàng loạt và ảnh hồ sơ. Ca kiến trúc bổ sung đỏ trước khi gộp. Review xác nhận các route và thứ tự kiểm tra quyền được bảo toàn. Đã bổ sung kiểm tra người có quyền xem ảnh nhưng thiếu quyền cập nhật sẽ bị từ chối khi tải hoặc xóa ảnh.

Bản cuối có 269 file C#, 2.872 nút và 11.219 cạnh. Manifest có fingerprint `d6381c24fa3bdd80533b0f88daab1231f2391dce7b1cc106438ae50789a1aad5`. Graphify không trích ký hiệu từ hai file `Program.cs` dùng câu lệnh cấp cao nhất. Build Release không lỗi hoặc cảnh báo, backend đạt 113/113 ca với LocalDB, 0 ca bỏ qua và Web đạt 19/19 ca.
