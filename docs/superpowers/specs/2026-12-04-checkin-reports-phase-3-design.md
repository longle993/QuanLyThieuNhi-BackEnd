# Đặc tả giai đoạn 3 báo cáo điểm danh

## Phạm vi

Thêm báo cáo chuyên cần và báo cáo đi muộn/về sớm vào trang Web /checkin-ops. Dùng báo cáo chỉ đọc trên dữ liệu giai đoạn 1 và 2. Giữ nguyên màn hình báo cáo CheckInApp cũ và API Android.

## Hợp đồng

- GET /api/checkin-ops/reports/attendance nhận yearId, fromDate, untilDate, classId tùy chọn, personType tùy chọn (Student hoặc Catechist), page mặc định 1, pageSize mặc định 25. Trả items, total, page, pageSize, expected, present, absent. Mỗi hàng nhóm theo cặp loại + ID người, gồm personId, personType, fullName, saintName, expected, present, absent. Tổng trên toàn tập lọc trước phân trang. Họ tên lấy từ snapshot gần nhất trong tập báo cáo đã lọc quyền, theo ngày, giờ mở và ID buổi giảm dần.
- GET /api/checkin-ops/reports/timing nhận các bộ lọc trên và violation tùy chọn (late hoặc early). Khi không chọn vi phạm, hiển thị các lượt có ít nhất một vi phạm. Trả items, total, page, pageSize, totalLateMinutes, totalEarlyMinutes. Mỗi lượt gồm sessionId, date, classId, className, personId, personType, fullName, saintName, opensAtUtc, closesAtUtc, inAtUtc, outAtUtc, lateMinutes, earlyMinutes, adjusted (đã có audit chỉnh). Tổng theo bộ lọc trước phân trang. Nếu hàng vừa đến muộn vừa về sớm và có lọc riêng, vẫn trả cả hai số phút trong hàng.
- Ngày theo giờ Việt Nam, fromDate/untilDate tính cả hai, tối đa 92 ngày, nằm trong năm học. PageSize tối đa 200. Thiếu/sai đầu vào trả 400, thiếu quyền 403, năm học không có trả 404. Chỉ đọc bằng cookie Identity theo pipeline CheckInOps và quyền BUOI_DIEM_DANH:REPORT bổ sung vào luồng Web.
- Admin hoạt động đọc toàn bộ buổi của năm. Người khác chỉ đọc buổi của lớp mà mình có phân công hiệu lực vào ngày buổi. Áp phạm vi trước mọi tổng, phân trang và danh sách. Nếu chọn một lớp ngoài phạm vi của cả khoảng ngày trả 403. Phạm vi có thể gồm một phần ngày trong khoảng nên chỉ lấy buổi đúng khoảng phân công.

## Quy tắc tính

- Chỉ tính buổi đã kết thúc (closesAtUtc <= UTC hiện tại), không hủy. Dùng từng snapshot roster của buổi và cờ bật nhóm. Khi cùng người chuyển lớp, lịch sử vẫn tính đúng theo lớp của từng buổi. Một buổi có thể đếm hai người khác loại có cùng GUID mà không gộp.
- Có mặt khi record hiện hành có Present=true. Vắng gồm bản ghi đã chỉnh vắng và người không có record. Always expected = present + absent. Không suy từ receipt quét hoặc từ ghi danh hiện tại.
- Trễ = làm tròn lên số phút dương từ giờ mở đến giờ vào. Sớm = làm tròn lên số phút dương từ giờ ra đến giờ đóng. Thiếu giờ ra không được tính về sớm. Chỉ lấy người hiện diện có giờ vào. Mốc đúng giờ cho 0. Tính thời lượng UTC thực tế trước khi làm tròn lên.
- Sắp xếp chuyên cần ổn định theo tên, loại, ID; timing ngày giờ mở giảm dần rồi session ID, loại, ID người. Số liệu là dữ liệu hiện hành khi truy vấn, cập nhật sau khi chỉnh điểm danh.
- Web có thể mở báo cáo khi chỉ chọn năm học. Web có lọc khoảng ngày, lớp hoặc tất cả lớp, nhóm, và lọc vi phạm cho báo cáo giờ. Hiển thị tổng và phân trang. CSV và báo cáo lịch theo cá nhân nằm ngoài lát cắt này.

## Nghiệm thu

Dùng SQL Server với fixture cô lập để xác minh đóng, hủy, buổi đang mở, roster đã mở sau chuyển lớp, trạng thái đã chỉnh, phút lẻ, giờ ra thiếu, phạm vi lớp, phân trang và tổng. Web build và test client, sau đó xác nhận kịch bản hiển thị trên trình duyệt thử nghiệm.
