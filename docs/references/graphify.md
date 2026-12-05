# Đối chiếu cấu trúc bằng Graphify

Graphify lập đồ thị cú pháp cục bộ từ mã C# của QuanLyThieuNhi. Script dùng file Git đang theo dõi và file C# mới chưa bị ignore. Phạm vi bỏ qua thư mục migration, file cấu hình, cơ sở dữ liệu và source của CheckInApp. Các tùy chọn `--code-only` và `--no-label` cho phép chạy tại máy mà không cần khóa API.

## Dựng lại trên Windows

Chạy ở thư mục gốc của repo bằng PowerShell 7. Lần đầu, cài Graphify trong môi trường Python riêng.

```powershell
$graphifyEnv = Join-Path $env:LOCALAPPDATA 'QLTN-Graphify/venv'
python -m venv $graphifyEnv
$graphifyPython = Join-Path $graphifyEnv 'Scripts/python.exe'
& $graphifyPython -m pip install graphifyy==0.9.126
```

Sau đó chạy [script dựng đồ thị](../../tools/Update-CodeGraph.ps1). Mỗi lượt tạo một bản riêng. Dòng cuối của script là đường dẫn thư mục kết quả.

```powershell
$graphifyPython = Join-Path $env:LOCALAPPDATA 'QLTN-Graphify/venv/Scripts/python.exe'
$graphOut = & .\tools\Update-CodeGraph.ps1 -Python $graphifyPython | Select-Object -Last 1
Invoke-Item (Join-Path $graphOut 'graph.html')
```

## Mở bản quét thành công gần nhất

Chạy từ bất kỳ thư mục nào. File `latest-quanlythieunhi.json` được cập nhật sau khi đồ thị, báo cáo và manifest đã ghi xong.

```powershell
$graphRoot = Join-Path $env:LOCALAPPDATA 'QLTN-Graphify'
$scan = Get-Content -LiteralPath (Join-Path $graphRoot 'latest-quanlythieunhi.json') -Raw | ConvertFrom-Json
Invoke-Item $scan.graphHtml
Get-Content -LiteralPath $scan.manifest -Raw | ConvertFrom-Json |
    Select-Object repositoryPath, commit, isDirty, startedAtUtc, completedAtUtc, fileCount, fingerprintSha256
```

`source-manifest.json` ghi commit và trạng thái Git khi bắt đầu quét, cùng SHA-256 của từng file đã sao chép vào snapshot. Khi `isDirty` là `true`, dùng danh sách hash để xác định mã đã quét. Fingerprint được tính trên các dòng `<sha256 chữ thường><hai dấu cách><đường dẫn tương đối>`, theo thứ tự ordinal của đường dẫn, mã hóa UTF-8 và nối bằng LF, không có LF cuối.

## Tra theo action

- **`graph.html`** mở đồ thị trong trình duyệt. Tìm một lớp rồi chọn nút liên quan để xem cạnh và vị trí source.
- **`GRAPH_REPORT.md`** cho biết quy mô, các cụm và những nút có nhiều liên kết.
- **`graph.json`** là đầu vào khi tra bằng lệnh hoặc đưa cho agent phân tích.

Bắt đầu từ route của nghiệp vụ trong [bản đồ nghiệp vụ](../business/MAP.md), xác định tên action trong controller, rồi truy vấn đúng ký hiệu.

```powershell
$graphifyPython = Join-Path $env:LOCALAPPDATA 'QLTN-Graphify/venv/Scripts/python.exe'
& $graphifyPython -m graphify explain 'CheckInOpsController.CheckInStudent' --graph $scan.graphJson
& $graphifyPython -m graphify explain 'GiaoLyVienController.CommitImport' --graph $scan.graphJson
& $graphifyPython -m graphify explain 'BaseController.ImportExcel' --graph $scan.graphJson
```

| Luồng | Các bước cần mở và đối chiếu |
| --- | --- |
| Quét thẻ thiếu nhi trên Web | [Action CheckInStudent](../../QuanLyThieuNhi/Controllers/CheckInOpsScanController.cs) tạo `AndroidCheckInApiRequest`. Kiểm tra command và handler tại [RecordAndroidCheckIn.cs](../../QuanLyThieuNhi.Application/Commands/Android/RecordAndroidCheckIn.cs), rồi xác nhận `IAndroidCheckIn` được gắn với `AndroidCheckInService` trong [đăng ký Persistence](../../QuanLyThieuNhi.Persistence/DependencyInjection.cs). |
| Xác nhận nhập Excel giáo lý viên | [Action CommitImport](../../QuanLyThieuNhi/Controllers/GiaoLyVienController.Excel.cs) gọi [BaseController.ImportExcel](../../QuanLyThieuNhi/Controllers/BaseController.Excel.cs). Theo [ImportExcelCommand và handler](../../QuanLyThieuNhi.Application/Commands/Excel/Import/ImportExcelCommand.cs), sau đó xác nhận đăng ký `IExcelStore` trong [Persistence](../../QuanLyThieuNhi.Persistence/DependencyInjection.cs) và `IExcelWorkbook` trong [Infrastructure](../../QuanLyThieuNhi.Infrastructure/DependencyInjection.cs). |

Nếu có nhiều ký hiệu trùng tên, dùng dạng `đường/dẫn/file.cs::TênKýHiệu` hoặc ID nút từ kết quả Graphify. `path` cho biết cách các ký hiệu nối trên đồ thị. Cạnh `contains` hoặc `imports` có thể đi qua namespace chung, kể cả khi mang nhãn `EXTRACTED`. Đọc trực tiếp binding, policy, đăng ký MediatR và DI, rồi kiểm tra hành vi qua test.
