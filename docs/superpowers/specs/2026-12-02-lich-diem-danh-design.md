# Thiết kế lịch điểm danh

`LichDiemDanh` lưu một buổi đã lên lịch với ID, ngày, giờ bắt đầu, giờ kết thúc và hai cờ đối tượng. Thứ được tính từ ngày. Một buổi phải dành cho ít nhất một trong hai nhóm. SQL Server lưu lịch trong một bảng thường.

Giờ bắt đầu phải trước giờ kết thúc và cả hai thuộc cùng ngày. Hai buổi cùng ngày bị từ chối khi giờ bắt đầu của mỗi buổi nằm trước giờ kết thúc của buổi kia. Quy tắc áp dụng cho mọi nhóm đối tượng. Hai buổi liền kề được phép. Khi sửa, bỏ qua bản ghi đang sửa.

Tạo hàng loạt nhận khoảng ngày tính cả hai đầu, khung giờ, danh sách thứ và hai cờ đối tượng. Chỉ sinh lịch cho ngày có thứ đã chọn. Cả đợt được ghi trong một giao dịch. Một xung đột khiến cả đợt bị từ chối.

API dùng `/api/LichDiemDanh` cho danh sách và tạo đơn, `/{id:guid}` cho xem chi tiết, sửa và xóa, `/bulk` cho tạo hàng loạt. Danh sách lọc được theo đối tượng và khoảng ngày. Một buổi dành chung xuất hiện trong cả hai bộ lọc đối tượng. Tạo đơn trả `201` và `Location`. Sửa và xóa thành công trả `204`. Xung đột lịch trả `409`.

Quyền `LICH_DIEM_DANH` dùng bốn hành động `VIEW`, `CREATE`, `UPDATE` và `DELETE` theo mẫu phân quyền hiện tại. Tạo hàng loạt dùng `CREATE`.
