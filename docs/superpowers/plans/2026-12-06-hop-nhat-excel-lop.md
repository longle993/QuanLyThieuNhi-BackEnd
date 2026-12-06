# Kế hoạch hợp nhất Excel lớp

Theo [spec Excel lớp](../specs/2026-12-06-hop-nhat-excel-lop.md).

1. Reviewer đối chiếu spec với mã backend, caller Web, bộ lọc và các hành vi phải giữ.
2. Test engineer viết test HTTP và Web, chạy đỏ vì alias còn hoạt động, POST chuẩn thiếu CSRF và Web còn dùng URL cũ. Khóa assertions trước khi sửa mã sản phẩm.
3. Senior dev bỏ các action Excel catalog, đặt bộ lọc CSRF trên hai POST chuẩn và giữ các URL bulk. Chuyển Web sang route chuẩn với tên query trong spec.
4. Chạy bộ test đã khóa đến khi xanh. Reviewer đối chiếu lại spec và mã, giao senior dev sửa phát hiện nếu có.
5. Chạy build Release, toàn bộ test backend với LocalDB, test JavaScript và build Web. Ghi kết quả nghiệm thu.

Kết quả khóa test. Backend có 1 ca đạt và 2 ca đỏ đúng mục tiêu vì POST chuẩn chưa đòi CSRF và alias vẫn hoạt động. Web có 3 ca đạt và 1 ca đỏ vì chưa có đường gọi Excel lớp theo route chuẩn.

Kết quả nghiệm thu. Các ca đã khóa đạt trên bản triển khai. Reviewer đối chiếu spec, test và mã, không phát hiện điểm chặn. Build Release và build Web thành công, 101 test LocalDB và 17 test Web đạt trong lượt đầy đủ.
