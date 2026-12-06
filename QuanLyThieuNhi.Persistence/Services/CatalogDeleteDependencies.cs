using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Domain.Entities.Attendance;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class CatalogDeleteDependencies(AppDbContext db) : ICatalogDeleteDependencies
{
    public async Task<CatalogDeletePreview> PreviewAsync(CatalogKind kind, Guid[] ids, CancellationToken ct)
    {
        var query = kind switch
        {
            CatalogKind.Years => db.NamHocs.AsNoTracking().Where(x => ids.Contains(x.Id)).Select(x => new CatalogDeleteItem(
                x.Id, x.TenNamHoc, db.Lops.Any(lop => lop.NamHocId == x.Id) || db.GhiDanhs.Any(record => record.NamHocId == x.Id)
                    ? "Năm học còn lớp hoặc ghi danh."
                    : db.AttendanceSessions.Any(row => row.YearId == x.Id) ||
                        db.WeeklyAttendanceSlots.Any(row => row.YearId == x.Id) ||
                        db.AttendanceEnrollmentPeriods.Any(row => row.YearId == x.Id) ||
                        db.CatechistAssignments.Any(row => row.YearId == x.Id) ? "Năm học có dữ liệu vận hành điểm danh." : null)),
            CatalogKind.Classes => db.Lops.AsNoTracking().Where(x => ids.Contains(x.Id)).Select(x => new CatalogDeleteItem(
                x.Id, x.TenLop, db.GhiDanhs.Any(row => row.LopId == x.Id) ? "Lớp còn ghi danh."
                    : db.AttendanceSessions.Any(row => row.ClassId == x.Id) || db.WeeklyAttendanceSlots.Any(row => row.ClassId == x.Id) ||
                        db.AttendanceEnrollmentPeriods.Any(row => row.ClassId == x.Id) || db.CatechistAssignments.Any(row => row.ClassId == x.Id)
                        ? "Lớp có dữ liệu vận hành điểm danh." : null)),
            CatalogKind.Students => db.ThieuNhis.AsNoTracking().Where(x => ids.Contains(x.Id)).Select(x => new CatalogDeleteItem(
                x.Id, (x.TenThanh + " " + x.HoTenDem + " " + x.Ten).Trim(), db.GhiDanhs.Any(row => row.ThieuNhiId == x.Id)
                    ? "Thiếu nhi còn ghi danh."
                    : db.AttendanceRoster.Any(row => row.PersonType == AttendancePersonType.Student && row.PersonId == x.Id) ||
                        db.AttendanceEnrollmentPeriods.Any(row => row.StudentId == x.Id)
                        ? "Thiếu nhi có lịch sử điểm danh hoặc chuyển lớp." : null)),
            CatalogKind.Catechists => db.GiaoLyViens.AsNoTracking().Where(x => ids.Contains(x.Id)).Select(x => new CatalogDeleteItem(
                x.Id, (x.TenThanh + " " + x.HoTenDem + " " + x.Ten).Trim(), db.Users.Any(user => user.GiaoLyVienId == x.Id)
                    ? "Giáo lý viên đã gắn với tài khoản."
                    : db.AttendanceRoster.Any(row => row.PersonType == AttendancePersonType.Catechist && row.PersonId == x.Id) ||
                        db.CatechistAssignments.Any(row => row.CatechistId == x.Id)
                        ? "Giáo lý viên có lịch sử điểm danh hoặc phân công." : null)),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        var found = await query.ToDictionaryAsync(row => row.Id, ct);
        return new(ids.Select(id => found.GetValueOrDefault(id) ??
            new CatalogDeleteItem(id, id.ToString("D"), "Bản ghi không còn tồn tại.") { Exists = false }).ToArray());
    }
}
