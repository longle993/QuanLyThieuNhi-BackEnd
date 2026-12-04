# Kế hoạch giai đoạn 2 Web vận hành điểm danh

**Đặc tả** [Giai đoạn 2](../specs/2026-12-04-checkin-web-phase-2-design.md)

**Nền** QuanLyThieuNhi 6d3d79d và CheckInApp 7e83911. Hai worktree riêng. Dùng ASP.NET Core, Identity cookie, antiforgery, MediatR, EF Core SQL Server và React hiện có.

## Task và checklist

- [ ] **Khóa hợp đồng và test Red.** Reviewer so route, quyền và SQL với spec. Test dùng fixture HTTP và SQL LocalDB đã có guard bắt buộc đúng catalog tạo ngẫu nhiên, tránh fallback mặc định. Các ca mới phải biên dịch và thất bại vì thiếu hành vi. Ghi commit test.
- [ ] **Web auth và API nền.** Thêm Controllers/CheckInOpsAuthController.cs và CheckInOpsController.cs. Dùng Identity cookie riêng của Web với cơ chế hiện tại, chống CSRF cho cả login/logout và mutation, DTO quyền. Kiểm anonymous 401, thiếu quyền 403, token sai 400 và auth Android không đổi.
- [ ] **Lịch tuần và sinh buổi.** Thêm Application Commands/Queries/CheckInOps, Entities/Attendance, EF configurations, migration, service theo interface. Test hai slot, ngày địa phương, tạo lại cùng ID, thay/huỷ, trùng thủ công, race và không thay buổi đã mở.
- [ ] **Hiệu lực và snapshot.** Tái dùng PhanCong hiện có, thêm chuyển và resolver roster theo ngày. Test biên ngày chuyển, phạm vi hai lớp, ngày chồng, người rời lớp và dữ liệu snapshot không đổi. Giữ Excel Replace và DB đang có dữ liệu.
- [ ] **Sửa điểm danh và audit.** Tái dùng record, khoá ghi chung, bổ sung giờ ra và audit append-only. Test sửa thành công, sai version, thiếu lý do, sai loại/phạm vi, lỗi audit rollback, replay sau sửa và UTC timestamps.
- [ ] **Trang Web.** Thêm màn hình React độc lập theo đường /checkin-ops, bộ chọn năm/lớp, lịch và ngoại lệ, sinh buổi, phân công/chuyển, chỉnh theo roster và xem audit. Gắn proxy riêng cho /api/checkin-ops và tài liệu triển khai. Chạy npm build và kiểm tra luồng nếu có Web test/browser.
- [ ] **Đối soát.** Reviewer kiểm diff theo spec và test. Chạy toàn bộ .NET Release với LocalDB guard, EF no pending changes, build Web và rà diff. Ghi phần chưa nghiệm thu trên thiết bị/Dữ liệu thật. Commit cục bộ ở hai nhánh.

Senior sở hữu production backend và Web. Test sở hữu ca Red/Green độc lập. Reviewer chỉ đọc để không làm thay đổi sản phẩm hay assertion. Có thể khóa và triển khai theo lát cắt sau khi test của lát cắt đó Red.

## Bằng chứng bàn giao

- [x] Chốt spec, review trước Red và khóa các ca HTTP/SQL theo lát cắt. Ca worker Red được khóa ở 9ce76ed.
- [x] Triển khai backend, trang Web và worker tùy cấu hình. Soát lại phạm vi phân công, roster tương lai, quyền danh sách giáo lý viên và độ chính xác thời gian.
- [x] Release 76/76 test qua với SQL Server LocalDB trên catalog tạm. EF Core khớp migration.
- [x] Ba test Web qua, build Vite thành công và chạy smoke Edge với API mô phỏng.
- [ ] Nghiệm thu trình duyệt và Android cùng backend trên bản sao dữ liệu nghiệp vụ trước khi cắt chuyển.
