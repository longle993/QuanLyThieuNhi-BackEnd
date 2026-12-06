# Kế hoạch tách xóa danh mục và truy vấn danh mục điểm danh

Theo [spec](../specs/2026-12-06-tach-xoa-danh-muc-va-truy-van-diem-danh.md).

1. Reviewer soát spec với route, request, quyền, caller và hành vi hiện tại. Sửa mọi điểm lệch trước khi senior dev triển khai.
2. Viết test kiến trúc chứng minh controller gửi request theo đúng nhóm tài nguyên và bỏ các handler tổng hợp. Chạy test đỏ. Giữ lại kiểm thử tích hợp về quyền, phạm vi, dữ liệu phụ thuộc và HTTP của cả bốn tài nguyên.
3. Senior dev tách request API, command/query và handler. Tái sử dụng kiểm tra quyền ở `BaseController`, điều phối xóa danh mục theo giao dịch và bộ lọc danh mục điểm danh. Biên dịch và chạy test xanh.
4. Reviewer đối chiếu diff và bằng chứng đỏ–xanh với từng tiêu chí spec và từng bước plan. Senior dev sửa phát hiện cần thiết và reviewer kiểm tra lại. Điều phối chạy build Release, toàn bộ test LocalDB và Web trước khi bàn giao.

Review trước triển khai xác nhận spec và plan khớp route hiện tại, gồm cả các alias khác nhau giữa bốn controller. Sáu ca kiến trúc đỏ đúng lý do. Request xóa và truy vấn vẫn thuộc nhóm dùng chung cũ.

Trước khi sửa sản phẩm, ca HTTP bảo toàn hợp đồng cho ID không tồn tại đã đạt trên cả bốn tài nguyên. Đã chụp OpenAPI của build cũ để so sánh route, tham số, schema, trạng thái và phản hồi sau refactor.

Review sau triển khai yêu cầu chuyển cả bốn adapter HTTP điểm danh về nhóm tài nguyên và tăng độ sâu của test. Senior dev đã chuyển adapter. Test gọi trực tiếp các action trên cả bốn controller rồi kiểm tra request thực sự được gửi qua MediatR. Reviewer kiểm tra lại và xác nhận cả hai điểm đã được xử lý.

Bản cuối build Release với 0 lỗi và 0 cảnh báo, 118/118 ca backend đạt với LocalDB, 0 ca bị bỏ qua. CheckInApp Web đạt 19/19 ca và build Vite thành công. OpenAPI trước và sau đều có 145 đường dẫn và giống nhau sau khi loại URL máy chủ có cổng phát sinh riêng cho mỗi lần chạy.
