# Kế hoạch phân bổ các API còn lại của CheckInOps

Theo [spec ranh giới CheckInOps](../specs/2026-12-06-ranh-gioi-checkin-ops.md).

1. Viết và chạy đỏ ca HTTP danh mục theo scope, ngày hiệu lực và dashboard theo tài khoản. Kiểm tra Web ghép các mảng năm học, lớp, thiếu nhi và giáo lý viên.
2. Chia query tổng hợp thành bốn query và thao tác đọc đúng dữ liệu của từng tài nguyên. Chia sẻ kiểm tra phạm vi lớp và giữ thứ tự sắp xếp cùng các quy tắc quyền.
3. Đặt action vào các controller đích, chuyển hai action bố cục sang DashboardController và bỏ API tổng hợp.
4. Chuyển các đường gọi trong CheckInApp Web và proxy. Chạy các ca vừa khóa đến khi xanh.
5. Đối chiếu spec với diff, review cùng thay đổi Excel lớp, sửa phát hiện và chạy đầy đủ cả hai repo.

Trước triển khai, hai ca HTTP đỏ vì các route mới trả `404`. Hai ca JavaScript đỏ vì chưa có đường gọi từng tài nguyên và proxy còn định tuyến sai. Bổ sung xác nhận quyền vào fixture không phải quản trị viên theo góp ý review để kiểm tra trực tiếp phạm vi lớp và ngày đã nêu trong spec.

Kết quả nghiệm thu. Cả hai ca HTTP và hai ca JavaScript chuyển xanh. Reviewer đã kiểm tra bổ sung các ca phân quyền và xác nhận không có điểm chặn. Build Release và build Web thành công, 101 test LocalDB và 17 test Web đạt trong lượt đầy đủ.
