# Quy tắc theo từng giai đoạn cho API QuanLyThieuNhi

Các đường dẫn tính từ thư mục gốc repo. Mục **Bắt buộc** bảo đảm tính đúng đắn. Mục **Linh hoạt** phụ thuộc endpoint và mã lân cận. Mục **Có điều kiện** áp dụng khi gặp tình huống nêu trong mục đó.

## 1. Hợp đồng và endpoint tham chiếu

- **Bắt buộc** — Xác định route, phương thức HTTP, tên và nguồn tham số, cấu trúc response, status thành công, lỗi dự kiến và quyền truy cập. Đối chiếu phương thức và route với các action hiện có để phát hiện trùng hoặc chồng lấn. Với endpoint hiện có, xem bên gọi, metadata và phần triển khai trước khi thay đổi hợp đồng.
- **Linh hoạt** — Chọn tên DTO và mức chi tiết của request, response khi thiết kế hợp đồng mới. Chỉ trả các trường bên gọi cần.
- **Có điều kiện** — Với thao tác ghi có thể được gửi lại, xác định kết quả của lần gọi giống hệt tiếp theo và các tác động phụ có thể lặp lại. Khi đổi schema, xem dữ liệu hiện có và khả năng tương thích với bên gọi.
- **Mã tham chiếu** — `QuanLyThieuNhi/Controllers/GiaoLyVienController.cs` cho luồng nghiệp vụ, `LopController.cs` cùng thư mục cho ánh xạ response tại action và `AuthController.cs` cho Identity.

## 2. API và HTTP

- **Bắt buộc** — Với endpoint nghiệp vụ mới, dùng `BaseController` cùng `IApiRequest` khi yêu cầu không trả dữ liệu, hoặc `IApiRequest<T>` khi có kết quả. Đặt kiểu request HTTP trong project API. `ToRequest()` chỉ ánh xạ sang command hoặc query tương ứng. Kiểm tra tên tham số route, tên trong `[FromRoute]`, cấu trúc body và nguồn query khớp với action. Khi nhận dữ liệu từ nhiều nguồn, kiểm tra model binding thực tế và bảo đảm ID trong body không thay thế tài nguyên đã chọn qua route.
- **Bắt buộc** — Giữ status và body thực tế khớp với khai báo. Kiểm tra lỗi binding qua cấu hình trong `Program.cs` và ánh xạ exception của Domain hoặc Application trong `ApiExceptionHandler`. Giữ cấu trúc lỗi nhất quán với đường xử lý đã chọn. Phân biệt giá trị route sai định dạng, giá trị đúng định dạng nhưng không hợp lệ và giá trị không tìm thấy tài nguyên.
- **Linh hoạt** — Chọn overload `Handler` phù hợp với `200` có dữ liệu, `201` có ID và vị trí tài nguyên, hoặc `204` có body rỗng. Ánh xạ rõ từng kết quả khi hợp đồng có nhiều nhánh nghiệp vụ. Endpoint hiện có có thể gọi trực tiếp `SendAsync` hoặc dịch vụ Identity.
- **Có điều kiện** — Khi trả `201`, đối chiếu action đích và các giá trị route với GET. Xác minh người gọi có quyền có thể dùng URL trả về để truy cập bản ghi vừa tạo.
- **Mã tham chiếu** — `QuanLyThieuNhi/Controllers/BaseController.cs`, `QuanLyThieuNhi/Models/Interfaces/IApiRequest.cs`, `QuanLyThieuNhi/Models/Requests/`, `QuanLyThieuNhi/Program.cs` và `QuanLyThieuNhi/Middleware/ApiExceptionHandler.cs`.

## 3. Xác thực và phân quyền

- **Bắt buộc** — Chọn policy cho từng action theo yêu cầu nghiệp vụ. Kiểm tra xác thực và quyền thực hiện thao tác, gồm phạm vi bản ghi nếu quyền sở hữu hoặc quan hệ khác giới hạn truy cập. Kiểm tra response thực tế khi chưa xác thực hoặc bị từ chối quyền theo cơ chế đã cấu hình. Chỉ kỳ vọng response có cấu trúc `ApiResult` ở luồng thực sự trả cấu trúc đó.
- **Linh hoạt** — Dùng cơ chế phù hợp đã có, như yêu cầu đăng nhập, policy admin đang hoạt động hoặc `[Permission]`. Chỉ cho phép truy cập ẩn danh hoặc bật `allowActiveAdmin` khi hợp đồng cho phép.
- **Có điều kiện** — Khi thêm quyền, đối chiếu ID chức năng, ID hành động, liên kết giữa chúng, yêu cầu policy, quyền đã cấp và trạng thái hoạt động. Chỉ đổi dữ liệu khởi tạo khi ứng dụng cần cấp dữ liệu quyền mới.
- **Mã tham chiếu** — `QuanLyThieuNhi/Authorization/`, `QuanLyThieuNhi.Infrastructure/Authorization/`, `QuanLyThieuNhi.Persistence/Services/PermissionService.cs` và `QuanLyThieuNhi.Persistence/Seed/AuthorizationSeeder.cs`.

## 4. Application và kiểm tra đầu vào

- **Bắt buộc** — Đối chiếu kiểu từ `IApiRequest<T>` hoặc `IApiRequest` sang `IRequest<T>` hoặc `IRequest`, đến handler và kết quả. Truy cập dữ liệu qua interface của Application. Query chỉ đọc. Truyền `CancellationToken` tới các lời gọi bất đồng bộ có hỗ trợ.
- **Bắt buộc** — Đặt quy tắc đầu vào trong FluentValidation khi chúng phải áp dụng cho mọi bên gọi qua MediatR. Kiểm tra kiểu mà validator phục vụ và việc quét assembly để đăng ký validator. Phân biệt lỗi chuyển kiểu và thiếu body với dữ liệu đã đọc được nhưng không hợp lệ, như `Guid.Empty`, giá trị enum không hỗ trợ, trường quá dài hoặc tổ hợp trường sai quy tắc.
- **Linh hoạt** — Theo command/query lân cận khi chọn vị trí file và phạm vi truy cập của handler. Kiểm tra điều kiện phụ thuộc dữ liệu hiện tại trong handler hoặc service. Đồng bộ giới hạn đầu vào với schema lưu trữ thực tế.
- **Có điều kiện** — `ValidationBehaviors` hiện gọi `Validate()` đồng bộ. Với pipeline hiện tại, đặt phép kiểm tra dữ liệu bất đồng bộ trong handler hoặc service. Nếu chủ đích dùng quy tắc validator bất đồng bộ, cập nhật và kiểm chứng pipeline.
- **Mã tham chiếu** — `QuanLyThieuNhi.Application/DependencyInjection.cs`, `QuanLyThieuNhi.Application/Common/Behaviors/ValidationBehaviors.cs`, `QuanLyThieuNhi.Application/Commands/GiaoLyVienCommand/` và `QuanLyThieuNhi.Application/Queries/GiaoLyVien/`.

## 5. Domain

- **Bắt buộc** — Xác định trường bên gọi được đặt và trường ứng dụng kiểm soát. Kiểm tra bất biến và chuyển trạng thái hợp lệ trước khi ghi. Giữ các trường ngoài phạm vi nghiệp vụ và thông tin tạo bản ghi khi cập nhật.
- **Bắt buộc** — Mọi thao tác cập nhật thành công trên bản ghi có cột `UpdatedAt` phải lưu thời điểm UTC mới do server xác định. Áp dụng cho cập nhật toàn phần, một phần, hàng loạt và cả request gửi lại cùng giá trị nghiệp vụ. Giữ nguyên `CreatedAt`. Khi cập nhật bị từ chối, giữ nguyên timestamp đã lưu.
- **Linh hoạt** — Điều phối đơn giản trong handler và dùng mô hình Domain sẵn có. Đặt bất biến dùng chung ở nơi mọi ca sử dụng liên quan phải đi qua. Dùng lại kiểu cơ sở của Domain khi đúng ngữ nghĩa.
- **Có điều kiện** — Thêm entity, enum hoặc chuyển trạng thái khi nghiệp vụ cần. Kiểm tra cách dữ liệu hiện có và bên gọi diễn giải thay đổi.
- **Mã tham chiếu** — `QuanLyThieuNhi.Domain/Entities/`, `QuanLyThieuNhi.Domain/Enums/` và `QuanLyThieuNhi.Domain/Exceptions/`.

## 6. Persistence và Infrastructure

- **Bắt buộc** — Lần theo điểm lưu thực tế. Luồng ghi nghiệp vụ chuẩn điều phối qua service và lưu qua `IUnitOfWork`. Luồng dùng API của Identity có thể có cơ chế lưu riêng. Nếu cập nhật dựa vào cơ chế theo dõi thay đổi của EF, xác nhận entity đang được theo dõi và service dùng chung `AppDbContext` theo scope với unit of work.
- **Bắt buộc** — Lưu `UpdatedAt` trong cùng thao tác ghi dữ liệu cập nhật. Chỉ rõ cột này khi cập nhật hàng loạt hoặc chạy SQL trực tiếp qua đường không theo dõi entity.
- **Bắt buộc** — Khi chỉnh ánh xạ EF, kiểm tra `AppDbContext.OnModelCreating` và mô hình EF thực tế để xác nhận lớp cấu hình được áp dụng. Khi thêm dịch vụ, kiểm tra đăng ký DI và lifetime qua installer của API cùng các đăng ký trong Application, Infrastructure và Persistence.
- **Linh hoạt** — Dùng lại service và dạng truy vấn đáp ứng nghiệp vụ. Chọn các trường cần đọc hoặc tắt theo dõi thay đổi cho truy vấn chỉ đọc khi phù hợp và giữ được hành vi.
- **Có điều kiện** — Khi cần bảo đảm duy nhất dưới nhiều request đồng thời, xác định khóa nghiệp vụ và áp dụng ràng buộc trong SQL Server. Kiểm tra quy tắc so sánh chuỗi (collation), chuẩn hóa và giá trị null trên dữ liệu hiện có. `AnyAsync` chỉ giúp phát hiện sớm. Ánh xạ đúng lỗi vi phạm ràng buộc đã dự kiến thành conflict và giữ cách xử lý hiện hành cho các lỗi lưu trữ khác.
- **Có điều kiện** — Với thao tác ghi nhiều bước hoặc ghi cạnh tranh, kiểm tra tính nguyên tử, hành vi khi thử lại và cách báo xung đột. Khi schema đổi, kiểm tra migration, model snapshot, cách xử lý bản ghi cũ và việc bổ sung dữ liệu hoặc giải quyết bản ghi trùng trước khi áp dụng ràng buộc.
- **Mã tham chiếu** — `QuanLyThieuNhi.Persistence/AppDbContext.cs`, `QuanLyThieuNhi.Persistence/DependencyInjection.cs`, `QuanLyThieuNhi.Persistence/Configurations/`, `QuanLyThieuNhi.Persistence/Migrations/` và `QuanLyThieuNhi.Infrastructure/DependencyInjection.cs`.

## 7. Kiểm chứng xuyên tầng

- **Bắt buộc** — Rà diff và lần theo binding, policy, validation, handler, thao tác DB và response. Chạy build liên quan và các kiểm tra có sẵn. Báo riêng kết quả biên dịch, kết quả chạy thực tế, lỗi đã có từ trước và hạ tầng còn thiếu.
- **Bắt buộc** — Với bản ghi có `UpdatedAt`, viết test hồi quy trước khi triển khai cập nhật. Bắt đầu bằng một mốc thời gian đã biết rồi đọc lại bản ghi từ nơi lưu trữ sau thao tác. Xác nhận cập nhật thành công làm mới `UpdatedAt` và giữ `CreatedAt`. Kiểm thử request gửi lại cùng giá trị và trường hợp bị từ chối để xác nhận dữ liệu và mốc thời gian đã lưu được giữ nguyên khi bị từ chối. Dùng đồng hồ có thể kiểm soát nếu có và tính đến độ chính xác lưu trữ.
- **Linh hoạt** — Chọn ca kiểm thử đại diện cho phần thay đổi. Kiểm tra qua endpoint thật khi thay đổi binding, phân quyền hoặc response.
- **Có điều kiện** — Khi tính đúng đắn phụ thuộc ràng buộc SQL, ghi đồng thời hoặc migration với bản ghi cũ, kiểm chứng trên SQL Server trong môi trường thử nghiệm phù hợp. Báo rõ hành vi còn chưa kiểm chứng.

| Tình huống | Cần kiểm tra |
|---|---|
| GET theo ID | Binding đúng từ route, trả DTO khi tìm thấy, trả `404` khi không có, không ghi dữ liệu và áp quyền đúng. |
| POST tạo mới | Body hợp lệ, thiếu hoặc sai body, `201` có `Location` hoạt động, và conflict nếu nghiệp vụ quy định. |
| PUT nhận route và body | Route chọn tài nguyên, body chỉ sửa trường được phép, người thiếu quyền không ghi được, `204` có body rỗng và cập nhật hợp lệ lặp lại vẫn lưu `UpdatedAt` mới. |
| Gán tài khoản | Liên kết đã có, thiếu tài khoản hoặc bản ghi đích, liên kết xung đột, quyền liên quan và ghi đồng thời khi áp dụng. |
| Đăng nhập Identity hoặc API hiện có | Giữ hành vi xác thực, response và khả năng tương thích với bên gọi. |

## Điểm cần đối chiếu khi dùng mã tham chiếu

Dùng luồng `GiaoLyVien` làm mẫu và đọc lại mã trước khi áp dụng. Khi viết skill, action GET tham chiếu tên request khác với kiểu khai báo, request cập nhật tham chiếu DTO đang thiếu trong working tree, và `AppDbContext` chưa áp dụng lớp cấu hình EF cho `GiaoLyVien` và `Lop`. Kiểm tra lại các điểm này trên mã hiện tại và chỉ sửa khi thuộc phạm vi task.
