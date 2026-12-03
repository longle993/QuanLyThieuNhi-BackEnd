# Đặc tả Excel import và export theo template XML

## Mục tiêu

Chuyển Excel vào `QuanLyThieuNhi.Application/Commands/Excel`, tách thư mục và file `Import` và `Export`. Mỗi chiều có bộ template XML riêng. Người gọi chọn cấu hình bằng `templateId`. ClosedXML tiếp tục đọc và ghi workbook, còn XML mô tả bố cục, cột và quy tắc kiểm tra cấu hình được.

## Kiến trúc

- `Application/Commands/Excel/Import/` chứa request, handler, kiểm tra trước khi nhập và xử lý từng dòng. Query tải mẫu nhập nằm cạnh luồng Import. `Application/Commands/Excel/Export/` chứa request và handler xuất. Export tiếp tục là MediatR query chỉ đọc dù đặt trong cây thư mục Commands. Kiểu dùng chung và interface đặt cạnh hai luồng.
- `Infrastructure/Excel/Templates/` chứa `BaseTemplate.xml`, hai thư mục `Import/`, `Export/` và schema XML. BaseTemplate định nghĩa font, cỡ chữ và vị trí dòng tiêu đề, phụ đề, header, dữ liệu. Template con khai báo nội dung tiêu đề/phụ đề, nguồn dữ liệu, thứ tự trường, kiểu, ánh xạ và kiểm tra.
- Infrastructure tải template đi kèm bản triển khai, kiểm tra XML và tạo định nghĩa có kiểu. Tra cứu theo chiều Import/Export, danh mục và ID. Mỗi nguồn và cột được ánh xạ qua danh sách định danh đã đăng ký. Import sử dụng ánh xạ ghi được đăng ký riêng và tiếp tục áp dụng quy tắc nghiệp vụ.
- API giữ bốn route hiện tại trên từng danh mục. Bắt buộc truyền `templateId` qua query ở cả tải mẫu, kiểm tra, xác nhận và export. Thiếu ID trả 400. Template sai chiều, sai danh mục hoặc không tồn tại bị từ chối. Template tham chiếu nguồn ngoài phạm vi được phép cần kiểm tra quyền trên từng nguồn. Riêng dữ liệu lớp và ghi danh vốn có trong endpoint Thiếu nhi vẫn dùng chính sách Thiếu nhi hiện tại.
- Giữ hành vi `Skip`, `Replace`, quyền, giao dịch toàn file và liên kết hiện tại. Fingerprint của lượt nhập gồm định danh và bản sửa đổi hiệu lực của template, ngoài file, năm học và chế độ hiện có.

## Ví dụ minh họa XML

```xml
<template id="001" version="1" resource="GiaoLyVien">
  <parent form="BaseTemplate" />
  <tables>
    <table index="1" name="GiaoLyVien" />
  </tables>
  <title>Danh sách giáo lý viên</title>
  <subtitle>Thông tin hồ sơ</subtitle>
  <fields>
    <field columnName="TenThanh" header="Tên thánh" type="String"
           check="TenThanh &lt;&gt; ''" reference="1.TenThanh" />
  </fields>
</template>
```

`reference` dùng số thứ tự nguồn bắt đầu từ 1, sau đó là tên trường. Ví dụ `1.TenThanh` trỏ đến trường `TenThanh` của nguồn số 1. `columnName` định danh trường trong template, còn `header` là nhãn Excel. Điều kiện minh họa là phép so sánh trong bộ kiểm tra giới hạn, thực thi trên giá trị của dòng sau khi đọc. Đề xuất lỗi chỉ rõ dòng, cột và lý do.

## Quy tắc nhiều nguồn và kiểm tra dữ liệu

- Export có thể đọc nhiều nguồn qua truy vấn đăng ký sẵn. Nguồn thứ nhất là hồ sơ chính. Nguồn thứ hai trong mẫu Thiếu nhi là Lớp, liên kết qua GhiDanh của năm được chọn. GiaoLyVien và ThieuNhi là các mẫu riêng vì không có quan hệ nghiệp vụ trực tiếp. Thứ tự khai báo nguồn quyết định số trong reference. Điều kiện join, năm học và quyền nằm ở luồng C# đã đăng ký.
- Import ghi một hồ sơ chính mỗi dòng. Nguồn phụ hỗ trợ tra cứu lớp hoặc quan hệ được đăng ký. Thiếu nhi vẫn tạo hoặc chuyển ghi danh đúng năm. Các trường bắt buộc để tạo một hồ sơ phải có trong template Import. Trường tùy chọn bị bỏ khỏi template được giữ giá trị cũ khi Replace. Một ô trống thuộc cột đã khai báo vẫn được xử lý theo quy tắc của trường đó.
- check chỉ áp dụng trên dữ liệu import. Phiên bản đầu hỗ trợ phép so sánh có kiểu với literal và kiểm tra trống. Quy tắc lạ hoặc cột sai bị từ chối khi nạp cấu hình. Điều kiện được phân tích theo cú pháp giới hạn.

## Danh mục mẫu và phiên bản

- SQL Server có bảng ExcelTemplates. Khóa gồm chiều, danh mục và templateId. Mỗi bản ghi chứa phiên bản đang hiệu lực và SHA-256 của cấu hình hiệu lực. XML đi kèm bản triển khai là nguồn bố cục và ánh xạ. Một thay đổi template con hoặc BaseTemplate cần cập nhật phiên bản và mã băm trong migration phát hành. Runtime chỉ cấp file hoặc xử lý khi XML khớp bản ghi hiệu lực của DB. Sai cấu hình triển khai trả 500. Bản phát hành phối hợp cập nhật DB và các instance API cùng phiên bản.
- ID ban đầu dùng theo từng chiều gồm 001 Giáo lý viên, 002 Thiếu nhi và 003 Lớp. Tên route phải khớp danh mục đã đăng ký. ID không tồn tại trong chiều và danh mục đã chọn trả 404.
- Workbook tải từ /import/template mang metadata chiều Import, danh mục, templateId, phiên bản và mã băm hiệu lực. Import preview và commit cùng kiểm tra metadata trước khi phân tích dòng dữ liệu. Workbook hợp lệ nhưng thiếu metadata hoặc còn phiên bản cũ trả 409 kèm chỉ dẫn tải mẫu mới. Dữ liệu không mở được dưới dạng workbook trả 400. File thuộc danh mục, chiều hoặc ID khác cũng được báo xung đột. Một file Export dùng mẫu và metadata Export, người dùng tải mẫu Import hiện hành để chuẩn bị lượt nhập.
- Bản ghi đăng ký được kiểm tra lại bên trong giao dịch nhập, trước khi đọc biên nhận Idempotency-Key hoặc ghi dữ liệu. Preview thành công dùng phiên bản tại thời điểm kiểm tra. Client tạo Idempotency-Key mới cho file tải theo phiên bản mới. Nếu template đổi giữa preview và commit thì commit trả 409. Giữ nguyên Skip/Replace, ghi danh, QR, tài khoản và rollback trên lỗi.

## Tiêu chí nghiệm thu dự kiến

- [ ] Cùng một danh mục chọn được các template khác nhau và ra nội dung và thứ tự cột khác nhau theo XML.
- [ ] Template kế thừa đúng font, cỡ chữ, title/subtitle và vị trí dòng. Import đọc đúng header và data row theo cấu hình.
- [ ] Tham chiếu phân biệt được các cột trùng tên ở hai nguồn. Quy tắc XML hợp lệ chạy đúng, tham chiếu sai và quy tắc không hỗ trợ bị từ chối.
- [ ] Template Import và Export được tra cứu độc lập. Khi bật nhiều nguồn, API kiểm tra quyền và phạm vi của từng nguồn.
- [ ] Duy trì các ca Skip, Replace, bảo toàn liên kết, hoàn tác, lọc năm học và gửi lại an toàn.
- [ ] Reviewer đối chiếu spec với plan trước khi chốt bộ test. Agent test viết và chạy Red. Sau khi khóa test, agent senior triển khai đến Green. Reviewer so code với spec và agent test chạy lại bộ test.

## Phân công

| Vai trò | Trách nhiệm |
| --- | --- |
| Senior | Đề xuất hợp đồng, tách cấu trúc và triển khai sau mốc Red. |
| Test | Lập ma trận, viết test chấp nhận, chứng minh Red, khóa bộ test và xác minh Green. |
| Review | Đối chiếu spec với plan, rà bộ test và review độc lập diff cuối. |
