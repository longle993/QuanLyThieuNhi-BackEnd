# PLAN cho csharp-api-template

## Cách sử dụng

Gọi `$csharp-api-template` kèm mục tiêu và endpoint hoặc tính năng liên quan. Ví dụ, “thêm GET danh sách lớp”, “sửa PUT giáo lý viên để từ chối trạng thái không hợp lệ” hoặc “tách đoạn ánh xạ response trong controller, giữ nguyên hợp đồng”.

Trước khi viết code, đọc yêu cầu, lần theo endpoint và các bên gọi liên quan, rồi chọn luồng dựa trên **hành vi cần đạt**. Nếu chỉ được yêu cầu lập kế hoạch, dừng sau khi trình bày kế hoạch. Với việc nhỏ, kế hoạch có thể nằm trong vài dòng của phiên làm việc.

## Chọn luồng

| Câu hỏi | Luồng |
|---|---|
| Yêu cầu bổ sung endpoint hoặc chức năng nghiệp vụ chưa có? | **Thêm mới** |
| Yêu cầu sửa lỗi hoặc thay đổi kết quả, validation, quyền, dữ liệu hay hợp đồng của hành vi hiện có? | **Chỉnh sửa** |
| Yêu cầu thay đổi cấu trúc C# mà vẫn giữ nguyên hành vi quan sát được? | **Refactor** |

Nếu yêu cầu gồm nhiều phần, phân loại từng phần và ghi thứ tự thực hiện. Một yêu cầu gọi là “refactor” nhưng thay đổi status code, JSON, quyền truy cập, thời điểm lưu hoặc `UpdatedAt` thuộc luồng **chỉnh sửa** cho phần thay đổi hành vi. Tách bước cấu trúc độc lập và thực hiện theo hướng dẫn của `csharp-refactoring`.

## Skill cần dùng

| Thời điểm | Skill |
|---|---|
| Trước khi lập kế hoạch hoặc code | Dùng `using-superpowers` để chọn quy trình phù hợp và nạp các skill liên quan. Dùng `csharp-expert` để đọc project sở hữu thay đổi và chọn skill .NET chuyên trách. |
| Trong suốt quá trình code | Áp dụng `ponytail`: dùng lại mẫu, service và interface hiện có khi phù hợp, giữ thay đổi nhỏ nhất đủ đáp ứng yêu cầu. |
| Khi thêm, sửa hoặc củng cố test | Dùng `code-testing` và framework kiểm thử đã xác nhận trong repo. Với code mới hoặc đổi hành vi, theo `test-driven-development` và chu trình Red–Green–Refactor. Khi chỉ chạy test .NET, dùng `run-tests`. |
| Khi refactor C# | Dùng `csharp-refactoring` trước khi sửa; phân loại thay đổi, lần theo tham chiếu thực tế và kiểm chứng tương đương. Nếu cần viết test để ghi nhận hành vi hiện tại, dùng thêm `code-testing`. |

Nạp skill theo tên từ môi trường hiện tại. Nếu thiếu skill, ghi rõ phần hướng dẫn hoặc kiểm chứng thiếu và dùng quy trình khả dụng tương ứng.

## Luồng thêm mới

1. Xác định ca sử dụng, method/route, đầu vào, status, response, lỗi và quyền. Chọn endpoint tương tự để đối chiếu và rà trùng route.
2. Lập bản đồ các tầng thực sự cần chạm theo [7 giai đoạn](references/stages.md). Với endpoint nghiệp vụ mới, chọn `BaseController`, `IApiRequest` hoặc `IApiRequest<T>`, command/query và handler tương ứng. Dùng lại service hoặc policy sẵn có khi đáp ứng yêu cầu.
3. Viết test và xác nhận thất bại vì thiếu hành vi. Triển khai lát cắt nhỏ nhất từ điểm vào HTTP đến kết quả, rồi chạy lại test. Nếu có cập nhật bản ghi với cột `UpdatedAt`, ghi UTC trong cùng thao tác lưu.
4. Kiểm chứng qua điểm vào phù hợp. Nêu bằng chứng cho hợp đồng mới, các lỗi dự kiến và tác động dữ liệu nếu có.

## Luồng chỉnh sửa

1. Lần theo bên gọi, hợp đồng hiện tại, handler, quyền và điểm ghi. Ghi rõ hành vi hiện tại, hành vi đích và những phần hợp đồng cần bảo toàn. Với lỗi, tái hiện và xác định nguyên nhân.
2. Viết test hồi quy và xác nhận thất bại đúng lý do. Sửa tại tầng sở hữu quy tắc hoặc nguyên nhân. Khi thay đổi thao tác cập nhật, áp dụng quy tắc `UpdatedAt` và kiểm tra dữ liệu đã lưu.
3. Chạy lại test hồi quy và kiểm tra các đường chạy liên quan. Nếu thay đổi có chủ đích chạm hợp đồng HTTP, quyền hoặc schema, kiểm tra thêm bên gọi, policy hoặc dữ liệu hiện có tương ứng.

## Luồng refactor

1. Ghi rõ thao tác cấu trúc và hành vi cần giữ: route, binding, status và JSON, quyền, validation, tác động dữ liệu và mốc thời gian nếu liên quan. Tìm tham chiếu theo ký hiệu và đối chiếu cách DI, serialization hoặc reflection sử dụng tên đó khi có liên quan.
2. Xác lập kết quả build/test làm mốc theo phạm vi mà `csharp-refactoring` yêu cầu. Khi bổ sung test ghi nhận hành vi hiện tại, xác nhận test đạt trước khi đổi cấu trúc.
3. Thực hiện từng thao tác cấu trúc nhỏ. Build và chạy test liên quan sau thay đổi. Báo ranh giới nào chưa kiểm chứng được. Đưa phần sửa hành vi, kể cả sửa quy tắc lưu `UpdatedAt`, sang luồng chỉnh sửa.

## Công nghệ và thiết kế

| Thành phần trong repo | Cách dùng |
|---|---|
| C# và ASP.NET Core Web API trên `.NET 10` | Controller nhận HTTP, binding và ánh xạ response. OpenAPI mô tả hợp đồng; cấu hình model binding và xử lý exception dùng các điểm nhập chung của API. |
| MediatR và FluentValidation | Command/query đi qua handler ở Application. Validator kiểm tra đầu vào dùng chung qua pipeline. Đặt kiểm tra cần đọc dữ liệu trong handler/service với pipeline đồng bộ hiện tại. |
| Domain | Chứa entity, enum và quy tắc nghiệp vụ. Giữ quy tắc HTTP tại API. |
| EF Core và SQL Server | Persistence triển khai interface của Application, cấu hình mô hình qua `AppDbContext` và quản lý migration. Dùng `IUnitOfWork` cho luồng ghi nghiệp vụ chuẩn. |
| ASP.NET Core Identity, policy và DI | Dùng Identity cho luồng tài khoản và xác thực. Infrastructure kết nối cơ chế permission và Persistence; đăng ký dịch vụ qua điểm cấu hình của từng project. |

Chiều tham chiếu project hiện tại là `API → Infrastructure → Persistence → Application → Domain`. Luồng xử lý nghiệp vụ đi từ controller qua MediatR đến handler, rồi gọi interface của Application khi cần dữ liệu. Đối chiếu `.csproj` và cấu hình hiện tại trước khi chọn phiên bản, thư viện hoặc công cụ kiểm thử.

## Nội dung tối thiểu của một kế hoạch

- Luồng đã chọn và lý do.
- Endpoint hoặc hành vi đích, hợp đồng và quyền cần giữ hoặc đổi.
- Tầng, file hoặc ký hiệu dự kiến tác động theo thứ tự thực hiện.
- Test cần viết hoặc chạy, mốc TDD hoặc bằng chứng giữ nguyên hành vi, và tiêu chí nghiệm thu.
