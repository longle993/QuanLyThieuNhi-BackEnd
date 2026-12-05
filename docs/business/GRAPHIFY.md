# Đối chiếu cấu trúc bằng Graphify

Graphify 0.9.126 trích xuất cây cú pháp tại máy từ 279 file code thuộc backend QuanLyThieuNhi và ứng dụng CheckInApp. Kết quả có 2.892 nút, 11.238 cạnh và 94 cụm. Bản quét dùng `--code-only`, tiếp theo là `cluster-only --no-label`. Phạm vi gồm các file C# và JavaScript/TypeScript đã chọn, bỏ migration sinh tự động, cấu hình môi trường và dữ liệu vận hành.

Khi đối chiếu, truy vấn `CheckInOpsScan` tìm được liên kết từ màn buổi điểm danh đến bộ quét và kiểm tra quyền của Web. Truy vấn `CheckInOpsController` tìm được các nhóm lịch, phân công, quét và in thẻ, sửa điểm danh, lịch sử và báo cáo cùng các handler tương ứng. Các quan hệ nghiệp vụ đi qua HTTP, chức năng Excel và quy tắc về quyền được đối chiếu trực tiếp với mã nguồn vì đồ thị cú pháp chỉ mô tả liên kết tĩnh.

Sau thay đổi lớn, cập nhật đồ thị cho source cần đối chiếu. Đọc [MAP](MAP.md) để chọn mô-đun, rồi kiểm tra quy tắc nghiệp vụ với luồng thực tế trước khi cập nhật tài liệu.
