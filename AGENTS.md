# QuanLyThieuNhi

## Đọc theo phạm vi công việc

- Bắt đầu từ [bản đồ nghiệp vụ](docs/business/MAP.md) khi công việc ảnh hưởng hành vi sản phẩm. Đọc module tương ứng và tra [kế hoạch nghiệp vụ](docs/business/PLAN.md) khi cần biết trạng thái hoặc tiêu chí nghiệm thu.
- Tra [tài liệu kỹ thuật](docs/references/README.md) khi cần hợp đồng tích hợp Web, Android hoặc Excel.
- Với API, tìm controller trong `QuanLyThieuNhi/Controllers`, lần theo command hoặc query MediatR trong `QuanLyThieuNhi.Application` và phần lưu dữ liệu trong `QuanLyThieuNhi.Persistence`. Thực thể và quy tắc miền nằm trong `QuanLyThieuNhi.Domain`. Mẫu Excel nằm trong `QuanLyThieuNhi.Infrastructure/Excel/Templates`.
- CheckInApp Web và Android nằm ở repo riêng. Khi thay đổi hợp đồng API được hai ứng dụng sử dụng, xác định caller chịu ảnh hưởng và kiểm tra khả năng tương thích.

## Build và kiểm thử

Chạy từ thư mục gốc của repo.

```powershell
dotnet build QuanLyThieuNhi.slnx -c Release
dotnet test QuanLyThieuNhi.Tests/QuanLyThieuNhi.Tests.csproj -c Release
```

Các ca SQL dùng SQL Server LocalDB và cần bật `QUANLY_EXCEL_SQL_TESTS=1` trong tiến trình chạy test. Để fixture tạo catalog thử nghiệm riêng. Chỉ chạy migration, seed hoặc nhập dữ liệu khi đã xác định đúng database đích. Khi báo kết quả, ghi rõ các ca SQL đã chạy hay bị bỏ qua.

## Phân vai khi dùng subagent

- `senior_dev` triển khai thay đổi trong phạm vi được giao và xác minh đường chạy chính.
- `test_engineer` kiểm tra theo tiêu chí nghiệm thu và báo bằng chứng kiểm thử.
- `reviewer` đối chiếu diff với yêu cầu, nghiệp vụ và các hợp đồng hiện có. Agent điều phối tổng hợp kết quả và giao phần sửa phát hiện.

Khi giao song song, ghi rõ phạm vi file của từng vai trò và tiêu chí cần kiểm chứng.

## Skill cho C# và API

- Dùng [using-superpowers](.agents/skills/using-superpowers/SKILL.md) để chọn quy trình, [csharp-expert](.agents/skills/csharp-expert/SKILL.md) để xác định phạm vi .NET và [ponytail](.agents/skills/ponytail/SKILL.md) để giữ thay đổi vừa đủ.
- Khi làm API, đối chiếu [csharp-api-template](.agents/skills/csharp-api-template/SKILL.md). Khi đổi cấu trúc C#, áp dụng [csharp-refactoring](.agents/skills/csharp-refactoring/SKILL.md) và kiểm chứng hợp đồng hiện có.
