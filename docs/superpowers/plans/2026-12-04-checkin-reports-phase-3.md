# Kế hoạch giai đoạn 3 báo cáo điểm danh

**Đặc tả** [Báo cáo điểm danh](../specs/2026-12-04-checkin-reports-phase-3-design.md)

**Nền** Hai nhánh main sau merge giai đoạn 2. Dùng lại roster, record, audit và cookie CheckInOps.

- [ ] Viết test HTTP SQL trên fixture CheckInApiFixture có guard đúng LocalDB. Khóa Red cho quyền và kết quả hai báo cáo trước khi code. Dùng clock cố định, một người có mặt, một người vắng, buổi hủy và buổi chưa đóng. Bao phủ phạm vi, số liệu trước phân trang và tính giờ.
- [ ] Thêm hợp đồng và query MediatR ở Application/Queries/CheckInOps, API riêng partial controller, validator và permission REPORT. Giữ JSON checkin-ops. Không thay API cũ.
- [ ] Triển khai đọc ở Persistence. Project theo snapshot, scope và thời gian trước khi tính, projection chỉ đọc. Không thay schema nghiệp vụ.
- [ ] Web thêm panel dưới /checkin-ops, chọn năm, lớp hoặc tất cả lớp, khoảng ngày, loại và bộ lọc vi phạm. Kiểm tra múi giờ +07, thông báo lỗi và phân trang.
- [ ] Review route và quyền qua hai tầng, đối chiếu các ca Red/Green, chạy toàn bộ SQL tests và Web build, kiểm tra browser và ghi phần chưa kiểm chứng.

## Bằng chứng bàn giao

- [x] Red 4 ca HTTP/SQL khóa tại d3339db. Reviewer đối chiếu spec, phạm vi và quy tắc thời gian.
- [x] Backend Release 80/80 test qua với SQL Server LocalDB trên catalog tạm. EF Core không có thay đổi model chưa ghi migration.
- [x] Web 4/4 test đạt, Vite build thành công và smoke Edge với API mô phỏng.
- [ ] Nghiệm thu trình duyệt với backend đã triển khai trên bản sao dữ liệu nghiệp vụ.
