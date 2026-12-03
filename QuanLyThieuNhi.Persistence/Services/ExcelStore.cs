using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Application.Commands.Excel.Import;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Persistence.Services;

public sealed class ExcelStore(AppDbContext db, IUnitOfWork unitOfWork) : IExcelStore
{
    public async Task<ExcelReport> ImportAsync(ImportExcelCommand request, ExcelTemplateDefinition definition, string fingerprint,
        Func<IReadOnlyList<ExcelRow>> read, CancellationToken ct)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var active = await ExcelTemplateCatalog.GetActiveAsync(db, definition.Revision.Key, ct);
            if (active != definition.Revision)
                throw ExcelTemplateSelection.StaleWorkbook();

            var rows = read();
            if (!request.Commit)
                return await StageAsync(request, rows, ct);

            var key = Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(request.IdempotencyKey!)));
            var userId = request.UserId!.Value;
            if (db.Database.IsSqlServer())
            {
                var lockName = $"excel-import:{userId:D}:{request.Resource}:{key}";
                var lockResult = await db.Database.SqlQuery<int>($"""
                    DECLARE @result int;
                    EXEC @result = sp_getapplock @Resource = {lockName}, @LockMode = 'Exclusive',
                        @LockOwner = 'Transaction', @LockTimeout = 5000;
                    SELECT @result AS [Value];
                    """).ToListAsync(ct);
                if (lockResult.Single() < 0)
                    throw new ResourceConflictException("Yêu cầu nhập Excel đang được xử lý. Hãy thử lại cùng Idempotency-Key.");
            }

            var previous = await db.ExcelImportReceipts.AsNoTracking().SingleOrDefaultAsync(
                x => x.UserId == userId && x.Resource == request.Resource && x.Key == key, ct);
            if (previous is not null)
            {
                if (previous.Fingerprint != fingerprint)
                    throw new ResourceConflictException("Idempotency-Key đã được dùng cho dữ liệu hoặc chế độ khác.");
                return JsonSerializer.Deserialize<ExcelReport>(previous.Report)!;
            }

            var report = await StageAsync(request, rows, ct);
            if (!report.Committed)
                return report;

            db.ExcelImportReceipts.Add(new ExcelImportReceipt
            {
                UserId = userId, Resource = request.Resource, Key = key, Fingerprint = fingerprint,
                Report = JsonSerializer.Serialize(report)
            });
            await unitOfWork.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return report;
        }
        catch (SqlException ex) when (ex.Number is 1205 or 547 or 2601 or 2627)
        {
            throw Conflict(ex);
        }
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException ||
            ex.InnerException is SqlException { Number: 1205 or 547 or 2601 or 2627 })
        {
            throw Conflict(ex);
        }
    }

    private static ResourceConflictException Conflict(Exception ex) =>
        new("Dữ liệu vừa thay đổi hoặc xung đột. Hãy kiểm tra lại và thử lại.", ex);

    private async Task<ExcelReport> StageAsync(ImportExcelCommand request, IReadOnlyList<ExcelRow> rows, CancellationToken ct)
    {
        await CheckYearAsync(request.NamHocId, ct);
        var valid = rows.Where(row => row.Error is null).ToArray();
        IReadOnlyList<Lop> classes = [];
        Dictionary<int, Lop>? classMatches = null;
        Dictionary<int, int>? classKeys = null;
        if (request.NamHocId is { } year)
        {
            classes = await db.Lops.AsNoTracking().Where(x => x.NamHocId == year).ToListAsync(ct);
            if (valid.Length > 0 && db.Database.IsSqlServer())
            {
                var rowsJson = JsonSerializer.Serialize(valid.Select(row =>
                {
                    var lop = request.Resource == ExcelResource.Lop ? (Lop)row.Entity : row.Class!;
                    return new { row.Number, Branch = (int)lop.PhanNganh, Name = lop.TenLop };
                }));
                // Use SQL Server's collation and padding rules for both uploaded and existing class names.
                var matched = await db.Database.SqlQuery<ClassMatch>($"""
                    SELECT input.[Number], MIN(input.[Number]) OVER (
                        PARTITION BY input.[Branch], input.[Name] COLLATE DATABASE_DEFAULT) AS GroupNumber,
                        lop.Id AS ExistingId
                    FROM OPENJSON({rowsJson}) WITH (
                        [Number] int, [Branch] int, [Name] nvarchar(50)) AS input
                    LEFT JOIN Lops AS lop ON lop.NamHocId = {year}
                        AND lop.PhanNganh = input.[Branch] AND lop.TenLop = input.[Name] COLLATE DATABASE_DEFAULT
                    """).ToListAsync(ct);
                var classesById = classes.ToDictionary(x => x.Id);
                classMatches = matched.Where(x => x.ExistingId.HasValue)
                    .ToDictionary(x => x.Number, x => classesById[x.ExistingId!.Value]);
                classKeys = matched.ToDictionary(x => x.Number, x => x.GroupNumber);
            }
        }

        IReadOnlyList<BaseUserEntity> people = [];
        if (request.Resource != ExcelResource.Lop && valid.Length > 0)
        {
            var days = valid.Select(row => ((BaseUserEntity)row.Entity).NgaySinh).Distinct().ToArray();
            var ids = valid.Where(row => row.Id.HasValue).Select(row => row.Id!.Value).Distinct().ToArray();
            people = request.Resource == ExcelResource.GiaoLyVien
                ? await db.GiaoLyViens.AsNoTracking().Where(x => days.Contains(x.NgaySinh) || ids.Contains(x.Id)).ToListAsync(ct)
                : await db.ThieuNhis.AsNoTracking().Where(x => days.Contains(x.NgaySinh) || ids.Contains(x.Id)).ToListAsync(ct);
        }

        var planned = ImportPlanner.Plan(request.Resource, request.Mode, rows, classes, people, classKeys, classMatches).ToArray();
        var errors = planned.Count(x => x.Action == "error");
        var committed = request.Commit && errors == 0;
        if (committed)
        {
            var existing = classes.Cast<BaseEntity>().Concat(people).ToDictionary(x => x.Id);
            var classLookup = classes.ToLookup(x => ((int)x.PhanNganh, x.TenLop.TrimEnd().ToUpperInvariant()));
            var additions = new List<ExcelRow>();
            for (var i = 0; i < planned.Length; i++)
            {
                if (planned[i].Action == "skip")
                    continue;
                var row = rows[i];
                if (row.Class is { } lop)
                    row = row with { Class = classMatches is null
                        ? classLookup[((int)lop.PhanNganh, lop.TenLop.TrimEnd().ToUpperInvariant())].Single()
                        : classMatches[row.Number] };
                if (row.Entity is Lop newClass)
                    newClass.NamHocId = request.NamHocId!.Value;
                var now = DateTime.UtcNow;
                row.Entity.UpdatedAt = now;
                row.Entity.CreatedAt = now;
                if (planned[i].ExistingId is { } oldId)
                {
                    var original = existing[oldId];
                    row.Entity.Id = original.Id;
                    row.Entity.CreatedAt = original.CreatedAt;
                    row.Entity.Status = original.Status;
                    if (row.Entity is Lop replacement && original is Lop oldClass)
                        replacement.SoLuong = oldClass.SoLuong;
                    PreserveOmittedFields(row, original);
                }
                additions.Add(row);
                planned[i] = planned[i] with { Id = row.Entity.Id };
            }

            await ApplyAsync(request.Resource, additions, planned.Where(x => x.Action == "replace")
                .Select(x => x.ExistingId!.Value).ToArray(), ct);
        }

        return new(planned.Length, planned.Count(x => x.Action == "create"), planned.Count(x => x.Action == "replace"),
            planned.Count(x => x.Action == "skip"), errors, committed, planned);
    }

    private static void PreserveOmittedFields(ExcelRow row, BaseEntity original)
    {
        if (row.PresentFields is not { } fields)
            return;

        if (row.Entity is GiaoLyVien teacher && original is GiaoLyVien originalTeacher)
        {
            if (!fields.Contains(nameof(GiaoLyVien.Email)))
                teacher.Email = originalTeacher.Email;
            if (!fields.Contains(nameof(GiaoLyVien.SoDienThoai)))
                teacher.SoDienThoai = originalTeacher.SoDienThoai;
        }
        if (row.Entity is ThieuNhi child && original is ThieuNhi originalChild &&
            !fields.Contains(nameof(ThieuNhi.SoDienThoaiPhuHuynh)))
            child.SoDienThoaiPhuHuynh = originalChild.SoDienThoaiPhuHuynh;
    }

    private async Task ApplyAsync(ExcelResource resource, IReadOnlyList<ExcelRow> additions, Guid[] replaced, CancellationToken ct)
    {
        List<GhiDanh> enrollments = [];
        List<PersonQrCode> qrCodes = [];
        List<AccountLink> accounts = [];
        if (replaced.Length > 0)
        {
            if (resource != ExcelResource.GiaoLyVien)
            {
                var query = resource == ExcelResource.Lop
                    ? db.GhiDanhs.Where(x => replaced.Contains(x.LopId))
                    : db.GhiDanhs.Where(x => replaced.Contains(x.ThieuNhiId));
                enrollments = await query.AsNoTracking().ToListAsync(ct);
                await query.ExecuteDeleteAsync(ct);
            }

            if (resource != ExcelResource.Lop)
            {
                var query = resource == ExcelResource.GiaoLyVien
                    ? db.PersonQrCodes.Where(x => x.GiaoLyVienId != null && replaced.Contains(x.GiaoLyVienId.Value))
                    : db.PersonQrCodes.Where(x => x.ThieuNhiId != null && replaced.Contains(x.ThieuNhiId.Value));
                qrCodes = await query.AsNoTracking().ToListAsync(ct);
                await query.ExecuteDeleteAsync(ct);
            }

            int deleted;
            if (resource == ExcelResource.GiaoLyVien)
            {
                var linked = db.Users.Where(x => x.GiaoLyVienId != null && replaced.Contains(x.GiaoLyVienId.Value));
                accounts = await linked.Select(x => new AccountLink(x.Id, x.GiaoLyVienId)).ToListAsync(ct);
                await linked.ExecuteUpdateAsync(set => set.SetProperty(x => x.GiaoLyVienId, (Guid?)null), ct);
                deleted = await db.GiaoLyViens.Where(x => replaced.Contains(x.Id)).ExecuteDeleteAsync(ct);
            }
            else if (resource == ExcelResource.ThieuNhi)
                deleted = await db.ThieuNhis.Where(x => replaced.Contains(x.Id)).ExecuteDeleteAsync(ct);
            else
                deleted = await db.Lops.Where(x => replaced.Contains(x.Id)).ExecuteDeleteAsync(ct);

            if (deleted != replaced.Length)
                throw new ResourceConflictException("Bản ghi vừa thay đổi. Hãy tải lại dữ liệu.");
        }

        db.AddRange(additions.Select(x => x.Entity));
        await unitOfWork.SaveChangesAsync(ct);

        if (resource == ExcelResource.ThieuNhi)
        {
            var existing = enrollments.ToDictionary(x => (x.ThieuNhiId, x.NamHocId));
            foreach (var row in additions)
            {
                var lop = row.Class!;
                var now = row.Entity.UpdatedAt;
                if (!existing.TryGetValue((row.Entity.Id, lop.NamHocId), out var enrollment))
                    enrollments.Add(GhiDanh.Create(row.Entity.Id, lop, now));
                else if (enrollment.LopId != lop.Id)
                    enrollment.MoveTo(lop, now);
            }
        }

        db.GhiDanhs.AddRange(enrollments);
        db.PersonQrCodes.AddRange(qrCodes);
        foreach (var account in accounts)
        {
            var count = await db.Users.Where(x => x.Id == account.Id && x.GiaoLyVienId == null)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.GiaoLyVienId, account.GiaoLyVienId), ct);
            if (count != 1)
                throw new ResourceConflictException("Không thể khôi phục liên kết tài khoản.");
        }
    }

    public async Task<IReadOnlyList<ExcelRow>> ExportAsync(ExcelTemplateDefinition definition, ExcelExportFilter filter, CancellationToken ct)
    {
        var resource = definition.Revision.Key.Resource;
        await CheckYearAsync(filter.NamHocId, ct);

        if (resource == ExcelResource.Lop)
        {
            var lops = await db.Lops.AsNoTracking().Where(x => x.NamHocId == filter.NamHocId
                && (filter.PhanNganh == null || x.PhanNganh == filter.PhanNganh)
                && (filter.Status == null || x.Status == filter.Status))
                .OrderBy(x => x.PhanNganh).ThenBy(x => x.TenLop).ToListAsync(ct);
            return lops.Select((x, i) => new ExcelRow(i + 2, x)).ToArray();
        }
        if (resource == ExcelResource.GiaoLyVien)
        {
            var people = await db.GiaoLyViens.AsNoTracking().Where(x => filter.Status == null || x.Status == filter.Status)
                .OrderBy(x => x.Ten).ThenBy(x => x.HoTenDem).ThenBy(x => x.Id).ToListAsync(ct);
            return people.Select((x, i) => new ExcelRow(i + 2, x)).ToArray();
        }

        var enrollments = await db.GhiDanhs.AsNoTracking().Where(x => x.NamHocId == filter.NamHocId
            && (filter.LopId == null || x.LopId == filter.LopId)
            && (filter.PhanNganh == null || x.Lop.PhanNganh == filter.PhanNganh)
            && (filter.Status == null || x.ThieuNhi.Status == filter.Status))
            .OrderBy(x => x.ThieuNhi.Ten).ThenBy(x => x.ThieuNhi.HoTenDem).ThenBy(x => x.ThieuNhiId)
            .Select(x => new { Person = x.ThieuNhi, x.Lop }).ToListAsync(ct);
        return enrollments.Select((x, i) => new ExcelRow(i + 2, x.Person, Class: x.Lop)).ToArray();
    }

    private async Task CheckYearAsync(Guid? year, CancellationToken ct)
    {
        if (year is { } id && !await db.NamHocs.AnyAsync(x => x.Id == id, ct))
            throw new NotFoundException(nameof(NamHoc), id);
    }

    private sealed record AccountLink(Guid Id, Guid? GiaoLyVienId);

    public sealed class ClassMatch
    {
        public int Number { get; set; }
        public int GroupNumber { get; set; }
        public Guid? ExistingId { get; set; }
    }
}
