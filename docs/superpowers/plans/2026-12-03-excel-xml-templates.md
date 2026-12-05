# Kế hoạch triển khai Excel theo mẫu XML

> **Quy trình** Dùng `subagent-driven-development` hoặc `executing-plans` theo phân công. Reviewer duyệt kế hoạch, Test chạy và khóa Red, Senior triển khai đến Green, Test xác nhận Green và Reviewer duyệt diff.

**Mục tiêu** Dùng mẫu XML có phiên bản SQL để nhập, xuất và kiểm tra Excel bằng `templateId`.

**Kiến trúc** Application điều phối MediatR. Infrastructure nạp mẫu đóng gói và xử lý workbook bằng ClosedXML. Persistence quản lý phiên bản SQL, truy vấn nguồn và giao dịch nhập.

**Công nghệ** .NET 10, ASP.NET Core, MediatR, EF Core, SQL Server, ClosedXML, XML Schema và xUnit.

**Đặc tả** [Excel import và export theo template XML](../specs/2026-12-03-excel-xml-template-design.md)

## Ràng buộc chung

- Giữ 12 route, multipart, report, quyền hiện hành, Idempotency-Key, hạn mức 5 MB và 2.000 dòng. Thêm query `templateId` bắt buộc dạng chuỗi. Giữ các bộ lọc và năm học hiện có.
- Khóa mẫu gồm chiều, tài nguyên và ID. ID `001` cho Giáo lý viên, `002` cho Thiếu nhi, `003` cho Lớp. Thiếu ID trả 400. Không có bản ghi đúng khóa trả 404. XML triển khai lệch DB trả 500.
- Tệp hỏng trả 400. Workbook đọc được nhưng thiếu metadata, sai mẫu, sai chiều hoặc stale trả 409 với hướng dẫn tải lại mẫu Import. Export dùng mẫu riêng.
- Import ghi một hồ sơ chính mỗi dòng. Giữ Skip, Replace, năm học, QR, tài khoản, ghi danh và tính nguyên tử. Export là query chỉ đọc.
- XML chọn từ danh sách nguồn và trường đăng ký. Check chỉ chạy khi Import. Join, quyền và ghi dữ liệu nằm trong C#.

## Trọng tâm review

- Hai nguồn có cùng tên trường. Dùng số thứ tự source chính xác ở nhiệm vụ 2 và 4.
- Cột tùy chọn bị lược khỏi template giữ giá trị trong Replace. Ô trống thuộc cột có khai báo được xử lý theo rule của cột ở nhiệm vụ 3 và 5.
- Một biên nhận thành công cũ còn tồn tại khi phiên bản thay đổi. Lần gửi lại phải trả 409 ở nhiệm vụ 5.
- Hai mẫu có cùng ID nhưng khác chiều hoặc tài nguyên. Tra theo đủ khóa và kiểm metadata ở nhiệm vụ 3 và 6.
- Thay đổi BaseTemplate đổi hash của mọi mẫu kế thừa. Kiểm tra ở nhiệm vụ 2 và 5.

Các đường dẫn `Application`, `Infrastructure`, `Persistence`, `API`, `Tests` dưới đây lần lượt chỉ các project `QuanLyThieuNhi.Application`, `QuanLyThieuNhi.Infrastructure`, `QuanLyThieuNhi.Persistence`, `QuanLyThieuNhi` và `QuanLyThieuNhi.Tests`.

## 1. Tách Application và chốt kiểu trao đổi

**File** Chuyển `Application/Excel/ExcelRequests.cs` thành `Application/Commands/Excel/ExcelContracts.cs`, `ExcelPorts.cs`, `Import/ImportExcelCommand.cs`, `Import/GetExcelImportTemplateQuery.cs` và `Export/ExportExcelQuery.cs`. Chuyển planner vào `Import/ImportPlanner.cs`. Đặt request và handler theo use case. Sửa các binding đã xác minh ở API, Infrastructure, Persistence và Tests.

**Giao diện**

- `ExcelTemplateKey(ExcelDirection Direction, ExcelResource Resource, string TemplateId)` và `ExcelTemplateRevision(ExcelTemplateKey Key, int Version, string Hash)`. Giữ giá trị enum ExcelResource cũ đã lưu trong receipt.
- `ImportExcelCommand(ExcelResource Resource, string TemplateId, Guid? NamHocId, ExcelMode Mode, byte[] Content, bool Commit, Guid? UserId, string? IdempotencyKey)` trả ExcelReport. `GetExcelImportTemplateQuery(ExcelResource Resource, string TemplateId)` và `ExportExcelQuery(ExcelResource Resource, string TemplateId, ExcelExportFilter Filter)` trả ExcelDownload.
- `IExcelTemplateCatalog.GetActiveAsync(ExcelTemplateKey key, CancellationToken ct)` trả `ExcelTemplateRevision?`. `IExcelTemplateDefinitions.Get(ExcelTemplateKey key)` trả `ExcelTemplateDefinition` đã xác thực. Chỗ gọi phân biệt bản ghi DB thiếu với XML triển khai thiếu.
- ExcelRow có `PresentFields` mang các khóa field đã khai báo, thêm vào hợp đồng nội bộ. Number giữ số dòng vật lý.

- [ ] Test giữ các assertion của planner hiện tại, chốt fixture và mốc Red cho các nhiệm vụ sau.
- [ ] Sau mốc Red, tách file, chuyển namespace và giữ query Export chỉ đọc.
- [ ] Build xác nhận các binding, không còn namespace cũ, MediatR đăng ký đủ ba handler. Chạy các test planner.

## 2. Loader XML, trường và check

**File** Tạo `Infrastructure/Excel/Templates/BaseTemplate.xml`, `ExcelTemplate.xsd`, `Import/{001,002,003}.xml`, `Export/{001,002,003}.xml`, `Infrastructure/Excel/XmlExcelTemplateDefinitions.cs`, `ExcelFieldRegistry.cs` và `ExcelImportCheck.cs`. Nhúng XML/XSD trong `Infrastructure/QuanLyThieuNhi.Infrastructure.csproj`, đăng ký loader trong `Infrastructure/DependencyInjection.cs`. Test `Tests/ExcelTemplateDefinitionTests.cs`.

**Giao diện** Seam internal `XmlExcelTemplateDefinitions.Load(Stream schema, Stream baseTemplate, IEnumerable<ExcelTemplateDocument> documents)`, trong đó `ExcelTemplateDocument(ExcelTemplateKey Key, Stream Xml)`. Expose internals cho Tests. Definition có Revision, Layout, Title, Subtitle, Sources, Fields theo thứ tự khai báo. Field có ColumnName, Header, Type, source ordinal, field key và check đã phân tích.

- [ ] Viết Red cho `LoadsTwoFieldSetsForSameResource`, `ResolvesSameNamedFieldsBySourceOrdinal`, `RejectsUnknownReferenceOrRule`, `BaseChangeChangesEffectiveHash`. Dùng fixture alternate cùng tài nguyên với ID và danh sách/thứ tự cột khác, trường trùng tên ở hai nguồn, XML sai XSD/DTD, ordinal trùng hoặc sai, thiếu required field, kiểu sai và check trên Export.
- [ ] Nạp XML qua XSD, cấm DTD và external resolver. BaseTemplate mặc định Calibri 11, title dòng 1, subtitle dòng 2, header dòng 4 và data dòng 5. Kiểm thứ tự, giới hạn vị trí, key trùng và tham chiếu `1.FieldName` với ordinal 1-based, đúng vị trí khai báo.
- [ ] Dùng danh sách mapping đọc/ghi tường minh. Mẫu Thiếu nhi có nguồn 1 ThieuNhi, nguồn 2 Lop. Lớp và Giáo lý viên chỉ có nguồn chính. Import phải khai báo đủ trường tạo hồ sơ và trường tra cứu bắt buộc của tài nguyên.
- [ ] Check hỗ trợ một phép so sánh `ColumnName op literal`, với `=`, `<>`, `<`, `<=`, `>`, `>=`. String/Guid/enum chỉ dùng equality/inequality. Số dùng literal thập phân invariant, ngày dùng literal ISO `yyyy-MM-dd`, string là literal nháy đơn với nháy đơn kép để escape, `''` biểu thị giá trị trống cho phép equality/inequality. Từ chối cột không tồn tại, kiểu/operator sai, logic ghép hoặc hàm khi nạp. Check chạy sau khi parse giá trị dòng.
- [ ] Tính SHA-256 từ BaseTemplate và template con. Với từng văn bản, bỏ BOM, chuẩn hóa CRLF/CR thành LF, mã hóa UTF-8, ghép `length:uint32-big-endian` rồi bytes theo thứ tự Base và con, lấy hex chữ hoa. Dùng cùng thuật toán cho giá trị migration. Quy tắc hash áp cho cấu hình hiệu lực, độc lập checkout Windows/Linux.
- [ ] Chạy lại `ExcelTemplateDefinitionTests` đến Green.

## 3. Workbook XML-driven và metadata

**File** `Infrastructure/Excel/ClosedXmlWorkbook.cs`, `Application/Commands/Excel/ExcelPorts.cs`, `Tests/ExcelWorkbookTests.cs`. Dùng registry và check ở nhiệm vụ 2.

**Giao diện** `IExcelWorkbook.Write(ExcelTemplateDefinition definition, IReadOnlyList<ExcelRow> rows, CancellationToken ct)` tạo mẫu nhập khi nhận danh sách rỗng hoặc workbook xuất. `IExcelWorkbook.Read(ExcelTemplateDefinition definition, byte[] content, CancellationToken ct)` kiểm metadata trước layout và dữ liệu. ClosedXML dùng custom properties dạng text gồm `ExcelDirection`, `ExcelResource`, `ExcelTemplateId`, `ExcelTemplateVersion` và `ExcelTemplateHash`. Direction và Resource dùng tên enum, Version decimal invariant, Hash hex chữ hoa.

- [ ] Viết Red `WritesConfiguredLayoutAndVersionMetadata`, `ReadsByConfiguredColumnsAndRunsImportCheck`, `RejectsMissingStaleOrForeignMetadata` và `BlankColumnRemainsDeclaredButOmittedColumnDoesNot`. Giữ hồi quy tệp hỏng, công thức, ngày, điện thoại dạng text và round-trip sau cập nhật fixture.
- [ ] Render đúng font, title/subtitle, header, data và freeze đến header. Giữ một worksheet, cập nhật preflight ZIP và giới hạn data row theo offset layout. Kiểm hàng cột theo schema. Giữ giới hạn ZIP và từ chối vùng gộp ngoài cấu hình.
- [ ] Đọc theo field mapping đã xác thực. Chuyển metadata thiếu/sai thành conflict trước đọc dữ liệu. Kiểm kiểu dữ liệu, áp check, trả lỗi dòng có tên cột và lý do. PresentFields phản ánh khai báo dù ô trống.
- [ ] Chạy lại `ExcelWorkbookTests` đến Green.

## 4. Nguồn dữ liệu, lọc năm và quyền

**File** `Persistence/Services/ExcelStore.cs`, `Application/Commands/Excel/Export/ExportExcelQuery.cs`, `API/Controllers/BaseController.Excel.cs`, `Tests/ExcelStoreTests.cs`, `Tests/ExcelTemplateApiTests.cs`.

**Giao diện** `IExcelStore.ExportAsync(ExcelTemplateDefinition definition, ExcelExportFilter filter, CancellationToken ct)` trả ExcelRow từ query đã đăng ký. Dùng nguồn chính theo route, nguồn phụ theo mapping đã xác thực. Handler sử dụng cùng definition cho kiểm quyền và truy vấn.

- [ ] Viết Red `ExportChildUsesEnrollmentOfRequestedYear`, `RequiresPermissionForAdditionalRegisteredSource` và `PreservesExistingChildPermissionForEnrollmentProjection`. Test có dữ liệu lớp ở hai năm và principal chỉ có quyền nguồn chính.
- [ ] Giữ quyền hiện tại cho projection Thiếu nhi → GhiDanh → Lớp và phạm vi năm học. Nguồn bổ sung ngoài projection sẵn có phải có query đăng ký và permission rõ ràng kiểm trước khi đọc workbook/dữ liệu. Giữ IMPORT/EXPORT trên tài nguyên chính và DELETE thêm cho Replace.
- [ ] Chạy lại bộ kiểm nguồn và quyền đến Green.

## 5. Danh mục SQL, giao dịch và idempotency

**File** Tạo `Persistence/ExcelTemplate.cs`, `Configurations/ExcelTemplateConfiguration.cs`, `Services/ExcelTemplateCatalog.cs` và migration `AddExcelTemplates` gồm designer, snapshot. Sửa `Persistence/AppDbContext.cs`, `DependencyInjection.cs`, `Services/ExcelStore.cs` cùng các handler. Test `Tests/ExcelStoreTests.cs`.

**Giao diện** Bảng ExcelTemplates có khóa Direction, Resource, TemplateId, cột Version và Hash. Migration tạo và seed 6 bản ghi phiên bản 1. `IExcelStore.ImportAsync(ImportExcelCommand request, ExcelTemplateDefinition definition, string fingerprint, Func<IReadOnlyList<ExcelRow>> read, CancellationToken ct)` giữ toàn bộ transaction và quyền sở hữu hiện tại. Dùng catalog cùng AppDbContext.

- [ ] Viết Red `CatalogRevisionOverridesPriorSuccessfulReceipt`, `SameRevisionRetryReturnsReceipt`, `ReplaceKeepsOmittedOptionalFieldButAppliesBlankDeclaredField`, `DeployedXmlHashMismatchFailsClosed` và `MigrationSeedsAllPackagedActiveRevisions`. Chạy LocalDB với `QUANLY_EXCEL_SQL_TESTS=1` trên DB riêng tự tạo.
- [ ] Tải mẫu/export đối chiếu catalog SQL và XML trước khi đọc nghiệp vụ hoặc cấp file. Không có bản ghi trả 404, revision/hash SQL và XML lệch nhau trả 500.
- [ ] Preview/commit tái kiểm catalog trong cùng giao dịch Serializable hiện có trước receipt hoặc ghi và giữ khóa đọc đến cuối giao dịch. Xác thực metadata theo revision vừa kiểm. Mẫu đã cũ trả 409 dù receipt đã tồn tại. Nếu SQL đổi giữa bước chọn mẫu và giao dịch, trả 409. Khi chọn mẫu lần đầu, XML/DB lệch trả 500. Test stale sau phát hành cần cấu hình XML và SQL mới khớp nhau. Giữ khóa theo Idempotency-Key và thứ tự dữ liệu trong giao dịch.
- [ ] Fingerprint là SHA-256 hex chữ hoa 64 ký tự của một cấu trúc có thứ tự cố định gồm chiều, tài nguyên, ID, phiên bản, hash template, mode, năm học và hash file. Dùng JSON array UTF-8 và chuẩn hóa các giá trị enum, Guid, null một cách nhất quán. Cột receipt `varchar(120)` không cần mở rộng. Hash cũ vẫn đọc được trong biên nhận cũ.
- [ ] Khi Replace, khôi phục giá trị trường tùy chọn thiếu trong PresentFields từ bản ghi cũ. Trường có trong mẫu tiếp tục áp quy tắc của ô trống hoặc giá trị mới. Chạy lại các test SQL về ID, ghi danh, QR, tài khoản, rollback và cùng khóa đồng thời.
- [ ] Áp migration trên LocalDB thử nghiệm. Kiểm model không còn thay đổi chưa có migration. Chạy lại test SQL đến Green.

## 6. Hợp đồng HTTP và bàn giao

**File** `API/Controllers/{Lop,GiaoLyVien,ThieuNhi,Base}Controller.Excel.cs`, `Tests/ExcelTemplateApiTests.cs`, [tài liệu nhập và xuất Excel](../../references/excel-import-export.md).

- [ ] Viết Red `RequiresTemplateIdAcrossRoutes`, `WrongDirectionOrResourceReturns404`, `StaleWorkbookReturns409WithDownloadInstruction`. Dùng fixture chỉ đăng ký một chiều cho ca sai chiều 404. Với ID trùng giữa hai chiều, workbook Export bị import từ chối 409. Kiểm OpenAPI có tham số bắt buộc, giữ mặc định Skip, response report lỗi dòng và export no-store.
- [ ] Bind `templateId` query dạng string ở cả 12 action và ánh xạ vào MediatR. Giữ route, filename, multipart, auth, năm học, filter, Idempotency-Key và cấu trúc response. Khai báo status 400/404/409 phù hợp.
- [ ] Cập nhật tài liệu chọn ID, tải lại mẫu, quyền, export riêng, triển khai migration khi đổi BaseTemplate hoặc template con.
- [ ] Build Release, chạy toàn bộ xUnit với LocalDB opt-in, EF model/snapshot và `git diff --check`. Test xác nhận Green, Reviewer so spec với diff.

## Bản đồ nghiệm thu

| Hành vi | Bằng chứng |
| --- | --- |
| Mẫu thay đổi nội dung và thứ tự cột theo ID, kế thừa bố cục BaseTemplate | Definition và Workbook tests |
| Trùng tên trường giữa hai nguồn, check đúng kiểu và chỉ Import | Definition, Workbook và Store tests |
| Tra theo chiều, tài nguyên, ID và quyền nguồn | API tests |
| Phiên bản SQL, hash BaseTemplate, stale cả preview và commit | Definition, Store, migration và API tests |
| Phạm vi năm học, Skip/Replace, ghi danh/QR/account, rollback và gửi lại | Planner và Store tests trên SQL Server LocalDB |

## Checklist bàn giao

- [x] Chốt spec và đối chiếu plan với reviewer.
- [x] Khóa 24 ca Red tại commit 4a529a9 trước khi viết code.
- [x] Hoàn thành các lát cắt Import, Export, XML, SQL và HTTP.
- [x] Review diff chính và xử lý các vấn đề phát hiện.
- [x] Xác minh 50/50 test Release với SQL Server LocalDB và EF model khớp migration.
