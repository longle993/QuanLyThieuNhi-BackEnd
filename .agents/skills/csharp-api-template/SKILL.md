---
name: csharp-api-template
description: Dùng khi thiết kế, triển khai, sửa hoặc review endpoint C# ASP.NET Core trong QuanLyThieuNhi, gồm hợp đồng HTTP, MediatR, phân quyền và lưu dữ liệu bằng EF Core.
---

# Mẫu API cho QuanLyThieuNhi

Tuân theo quy ước API của dự án và giữ hợp đồng mà bên gọi đang sử dụng. Đọc [hướng dẫn theo từng giai đoạn](references/stages.md) trước khi lập kế hoạch, viết code hoặc review. Đối chiếu mã nguồn hiện tại để nhận ra phần nào có thể làm mẫu và phần nào còn dang dở.

## Chọn mẫu theo endpoint

Trước khi viết code, đọc [PLAN](PLAN.md) để phân loại yêu cầu theo luồng **thêm mới**, **chỉnh sửa** hoặc **refactor**, chọn skill cần dùng và xác định cách kiểm chứng. Khi yêu cầu có nhiều loại thay đổi, chọn luồng cho từng phần.

- **Endpoint nghiệp vụ mới** — Dùng `BaseController → IApiRequest.ToRequest() → MediatR → handler ở Application`. Khi cần truy cập dữ liệu, đi qua `interface ở Application → triển khai ở Persistence → AppDbContext`. Đặt quyết định nghiệp vụ trong ca sử dụng và ánh xạ HTTP ở tầng API.
- **Endpoint hiện có** — Lần theo route, cách binding, policy và response. Giữ cách triển khai tại chỗ và hành vi mà bên gọi quan sát được, trừ phần yêu cầu cần thay đổi. `LopController` là ví dụ gọi trực tiếp `SendAsync` và ánh xạ lỗi trong action.
- **Luồng Identity** — Theo luồng xác thực sẵn có. Ví dụ, `AuthController` giao việc đăng nhập cho `SignInManager` và có hợp đồng HTTP riêng.

## Triển khai theo TDD

Dùng chu trình Red–Green–Refactor cho code API mới và thay đổi hành vi. Viết test tập trung vào hành vi cần có, rồi chạy để xác nhận test thất bại đúng lý do. Triển khai phần tối thiểu để test đạt, chỉnh lại mã nếu cần và chạy lại các kiểm tra liên quan.

## Các giai đoạn triển khai

| Giai đoạn | Cần xác nhận |
|---|---|
| 1. Hợp đồng | Phương thức và đường dẫn HTTP, nguồn đầu vào, kết quả phía gọi nhận được, đối tượng được gọi, phạm vi tài nguyên và hành vi khi gửi lại request. |
| 2. API | Kiểu request khớp từ binding và ánh xạ đến MediatR. Status, body, cấu trúc lỗi và OpenAPI thống nhất. Với `201 Created`, `Location` dẫn tới đúng tài nguyên qua GET. |
| 3. Phân quyền | Cơ chế xác thực và policy xác định đúng ai được thao tác trên tài nguyên nào. Kiểm tra các trường hợp được phép và bị từ chối. |
| 4. Application | Handler và validator liên quan được đăng ký, đồng nhất kiểu dữ liệu, thực thi quy tắc nghiệp vụ và truyền token hủy. |
| 5. Domain | Tuân thủ các trường được phép sửa, chuyển trạng thái và bất biến nghiệp vụ. Mọi cập nhật thành công của bản ghi có cột `UpdatedAt` đều làm mới giá trị cột đó. |
| 6. Persistence và đăng ký dịch vụ | Xác định điểm lưu, mô hình EF thực tế, đăng ký dịch vụ và các ràng buộc lưu trữ cần thiết. |
| 7. Kiểm chứng | Kiểm tra các đường chạy bị ảnh hưởng. Báo kết quả, giới hạn kiểm chứng và lỗi đã có từ trước. |

Áp dụng mọi giai đoạn liên quan. Xác định phần việc bổ sung dựa trên thay đổi thực tế. Truy vấn đọc có thể dùng lại interface và không cần lưu. Nếu mô hình làm đổi schema SQL, kiểm tra migration. Nếu thêm quyền, đối chiếu policy và dữ liệu cấp quyền.

Trước khi bàn giao, lần theo đường chạy thành công và từng đường lỗi bị thay đổi, từ HTTP qua các tầng liên quan rồi trở lại response. Ghi rõ kiểm tra đã thực hiện, vướng mắc và đường chạy chưa kiểm chứng.
